using System.Diagnostics;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Ksk.WebApi.Infrastructure;

/// <summary>
/// Translates unhandled infrastructure, concurrency, validation, and PostgreSQL exceptions
/// into RFC 7807 <see cref="ProblemDetails"/> responses without leaking stack traces.
/// </summary>
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        if (exception is ValidationException validationException)
        {
            var errors = validationException.Errors
                .GroupBy(e => string.IsNullOrWhiteSpace(e.PropertyName) ? "request" : e.PropertyName)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.ErrorMessage).Distinct().ToArray(),
                    StringComparer.Ordinal);

            var validationProblem = new HttpValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Dữ liệu không hợp lệ",
                Detail = "Một hoặc nhiều trường dữ liệu không hợp lệ.",
                Instance = httpContext.Request.Path
            };
            validationProblem.Extensions["traceId"] = traceId;

            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                Exception = exception,
                ProblemDetails = validationProblem
            });
        }

        var postgresException = FindPostgresException(exception);
        if (postgresException is not null)
        {
            return await WritePostgresProblemAsync(httpContext, postgresException, traceId);
        }

        if (exception is DbUpdateConcurrencyException)
        {
            logger.LogWarning(exception, "Optimistic concurrency conflict at {Path} (TraceId: {TraceId})",
                httpContext.Request.Path, traceId);

            return await WriteProblemAsync(
                httpContext,
                exception,
                StatusCodes.Status409Conflict,
                "Xung đột cập nhật đồng thời",
                "Dữ liệu đã được người dùng khác cập nhật trước đó. Vui lòng tải lại dữ liệu mới nhất và thử lại.",
                "Db.ConcurrencyConflict",
                traceId);
        }

        logger.LogError(exception, "Unhandled exception at {Path} (TraceId: {TraceId})",
            httpContext.Request.Path, traceId);

        return await WriteProblemAsync(
            httpContext,
            exception,
            StatusCodes.Status500InternalServerError,
            "Lỗi hệ thống",
            "Đã xảy ra lỗi hệ thống không mong muốn. Vui lòng thử lại sau hoặc liên hệ bộ phận kỹ thuật.",
            "System.UnexpectedError",
            traceId);
    }

    private async ValueTask<bool> WritePostgresProblemAsync(
        HttpContext httpContext,
        PostgresException pgEx,
        string traceId)
    {
        logger.LogWarning(
            pgEx,
            "PostgreSQL error SqlState={SqlState}, Constraint={ConstraintName} at {Path} (TraceId: {TraceId})",
            pgEx.SqlState,
            pgEx.ConstraintName,
            httpContext.Request.Path,
            traceId);

        var (statusCode, title, detail, errorCode) = pgEx.SqlState switch
        {
            PostgresErrorCodes.UniqueViolation => (
                StatusCodes.Status409Conflict,
                "Dữ liệu bị trùng lặp",
                MapUniqueViolationMessage(pgEx.ConstraintName),
                "Db.UniqueViolation"),

            PostgresErrorCodes.CheckViolation => (
                StatusCodes.Status422UnprocessableEntity,
                "Vi phạm ràng buộc dữ liệu",
                MapCheckViolationMessage(pgEx.ConstraintName),
                "Db.CheckViolation"),

            PostgresErrorCodes.RaiseException => (
                StatusCodes.Status422UnprocessableEntity,
                "Vi phạm quy tắc toàn vẹn dữ liệu",
                MapTriggerMessage(pgEx.MessageText),
                "Db.TriggerViolation"),

            PostgresErrorCodes.ForeignKeyViolation => (
                StatusCodes.Status409Conflict,
                "Xung đột tham chiếu dữ liệu",
                "Dữ liệu đang được tham chiếu hoặc đối tượng liên kết không tồn tại.",
                "Db.ForeignKeyViolation"),

            _ => (
                StatusCodes.Status500InternalServerError,
                "Lỗi cơ sở dữ liệu",
                "Không thể hoàn tất thao tác với cơ sở dữ liệu. Vui lòng thử lại sau.",
                "Db.DatabaseError")
        };

        return await WriteProblemAsync(httpContext, pgEx, statusCode, title, detail, errorCode, traceId);
    }

    private async ValueTask<bool> WriteProblemAsync(
        HttpContext httpContext,
        Exception exception,
        int statusCode,
        string title,
        string detail,
        string errorCode,
        string traceId)
    {
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };
        problem.Extensions["code"] = errorCode;
        problem.Extensions["traceId"] = traceId;

        httpContext.Response.StatusCode = statusCode;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problem
        });
    }

    private static PostgresException? FindPostgresException(Exception exception)
    {
        var current = exception;
        while (current is not null)
        {
            if (current is PostgresException pgEx)
            {
                return pgEx;
            }

            current = current.InnerException;
        }

        return null;
    }

    private static string MapUniqueViolationMessage(string? constraintName) =>
        constraintName switch
        {
            "user_accounts_username_key" => "Tên đăng nhập đã tồn tại trong hệ thống.",
            "user_accounts_email_key" => "Địa chỉ email đã được sử dụng cho tài khoản khác.",
            "practitioners_user_account_id_key" => "Tài khoản này đã được liên kết với một nhân sự y tế khác.",
            "practitioners_practitioner_code_key" => "Mã nhân sự y tế đã tồn tại.",
            "practitioners_license_number_key" => "Số giấy phép hành nghề (GPHN/CCHN) đã tồn tại.",
            "specialties_code_key" => "Mã chuyên khoa đã tồn tại.",
            "diagnostic_services_service_code_key" => "Mã dịch vụ cận lâm sàng đã tồn tại.",
            "uq_template_form_ver" => "Phiên bản biểu mẫu này đã tồn tại.",
            "uq_template_single_active" => "Mã biểu mẫu này đã có một phiên bản đang ở trạng thái ACTIVE.",
            "uq_param_def" => "Mã tham số lâm sàng đã tồn tại trong phiên bản biểu mẫu này.",
            "service_packages_package_code_key" => "Mã gói khám dịch vụ đã tồn tại.",
            "uq_pkg_item_specialty" => "Chuyên khoa này đã tồn tại trong gói khám.",
            "uq_pkg_item_diag" => "Dịch vụ cận lâm sàng này đã tồn tại trong gói khám.",
            "uq_practitioner_specialty_period" => "Nhân sự đã được phân công chuyên khoa này tại ngày hiệu lực đã chọn.",
            "uq_exam_cases_open_per_patient_purpose" => "Người khám hiện đang có hồ sơ KSK chưa hoàn tất cho cùng mục đích khám.",
            "uq_exam_cases_patient_per_contract" => "Người khám đã có hồ sơ KSK trong hợp đồng doanh nghiệp này.",
            "uq_batch_file_idempotency" => "Tệp Excel này đã được tải lên trước đó cho hợp đồng này.",
            "uq_diag_order_pending" => "Dịch vụ cận lâm sàng này đang ở trạng thái chờ kết quả cho hồ sơ hiện tại.",
            "uq_billing_single_confirmed_case" => "Hồ sơ khám này đã được xác nhận thanh toán trước đó.",
            "payment_records_receipt_code_key" => "Mã biên lai thu phí đã tồn tại trong hệ thống.",
            "uq_patient_identity" => "Số giấy tờ tùy thân (CCCD/Hộ chiếu) đã tồn tại trong danh mục người khám.",
            "corporate_contracts_contract_code_key" => "Mã hợp đồng khám đoàn đã tồn tại trong hệ thống.",
            "exam_cases_case_code_key" => "Mã hồ sơ khám đã tồn tại trong hệ thống.",
            "uq_station_case_specialty" => "Chuyên khoa này đã được chỉ định cho hồ sơ khám hiện tại.",
            "uq_batch_row_no" => "Số thứ tự dòng trong lô import bị trùng lặp.",
            "batch_import_rows_created_exam_case_id_key" => "Hồ sơ khám này đã được liên kết với một dòng import khác.",
            "vital_signs_exam_case_id_key" => "Hồ sơ khám này đã có bản ghi thể lực và sinh hiệu.",
            "uq_obs_station_param" => "Tham số lâm sàng này đã được ghi nhận trong trạm khám hiện tại.",
            "uq_conclusion_ver" => "Số phiên bản kết luận đã tồn tại cho hồ sơ này.",
            "uq_conclusion_case_id" => "Cặp mã hồ sơ và mã phiên bản kết luận bị trùng lặp.",
            "uq_conclusion_single_current" => "Hồ sơ khám đã có một phiên bản kết luận hiện hành.",
            "conclusion_versions_supersedes_id_key" => "Phiên bản kết luận cũ đã được thay thế trước đó.",
            _ => "Dữ liệu bị trùng lặp với bản ghi đã tồn tại trong hệ thống."
        };

    private static string MapCheckViolationMessage(string? constraintName) =>
        constraintName switch
        {
            "ck_users_roles_valid" => "Danh sách vai trò tài khoản không hợp lệ.",
            "ck_practitioners_license_dates" => "Ngày hết hạn giấy phép hành nghề phải sau ngày cấp.",
            "ck_spec_no_self_parent" or "ck_spec_two_level" => "Cấu trúc phân cấp chuyên khoa 2 tầng không hợp lệ.",
            "ck_ps_dates" => "Ngày kết thúc phân công chuyên khoa phải lớn hơn hoặc bằng ngày hiệu lực.",
            "ck_diag_cat" => "Nhóm dịch vụ cận lâm sàng không hợp lệ.",
            "ck_diag_type" => "Kiểu dữ liệu kết quả cận lâm sàng không hợp lệ.",
            "ck_diag_ref_male" or "ck_diag_ref_female" => "Khoảng tham chiếu bình thường (min/max) của dịch vụ cận lâm sàng không hợp lệ.",
            "ck_tpl_age" or "ck_tpl_dates" or "ck_tpl_mode" or "ck_tpl_status" => "Thông tin phiên bản biểu mẫu không hợp lệ.",
            "ck_param_type" or "ck_param_gender" or "ck_param_enum_opts" or "ck_param_valid_range" or "ck_param_norm_male" or "ck_param_norm_female" => "Định nghĩa tham số lâm sàng hoặc khoảng tham chiếu không hợp lệ.",
            "ck_pkg_purpose" or "ck_pkg_gender" or "ck_pkg_item_type" or "ck_pkg_item_gender" or "ck_pkg_item_xor" => "Thông tin gói khám hoặc hạng mục gói khám không hợp lệ.",
            "ck_case_billing_gate" => "Hồ sơ khám chưa được thanh toán hoặc chưa xác nhận công nợ hợp đồng.",
            "ck_case_amendment_state" => "Thông tin mở đính chính hồ sơ không hợp lệ (lý do tối thiểu 10 ký tự).",
            "ck_case_cancel_reason" => "Lý do hủy hồ sơ phải có tối thiểu 5 ký tự.",
            "ck_case_package_required" => "Hồ sơ khám theo gói bắt buộc phải gắn gói khám.",
            "ck_case_billing_mode" or "ck_case_contract_binding" => "Chế độ thanh toán hoặc liên kết hợp đồng đoàn không khớp với loại hình khám.",
            "ck_patient_vn_12digits" or "ck_patient_id_type" or "ck_patient_nationality" or "ck_patient_issued_date" or "ck_patient_gender" or "ck_patient_blood_type" => "Thông tin hành chính hoặc giấy tờ tùy thân của bệnh nhân không hợp lệ.",
            "ck_contract_dates" or "ck_contract_status" => "Thông tin thời hạn hoặc trạng thái hợp đồng đoàn không hợp lệ.",
            "ck_batch_status" or "ck_batch_counts" or "ck_batch_row_status" => "Trạng thái hoặc số liệu kiểm đếm của lô import Excel không hợp lệ.",
            "ck_pay_method" or "ck_pay_status" => "Phương thức hoặc trạng thái biên lai thu phí không hợp lệ.",
            "ck_vitals_bp_logic" => "Huyết áp tâm thu phải lớn hơn huyết áp tâm trương.",
            "ck_vitals_has_metric" => "Phải nhập ít nhất một chỉ số thể lực hoặc sinh hiệu.",
            "vital_signs_height_cm_check" or "vital_signs_weight_kg_check" or "vital_signs_pulse_rate_check" or
                "vital_signs_systolic_bp_check" or "vital_signs_diastolic_bp_check" or
                "vital_signs_respiratory_rate_check" or "vital_signs_temperature_c_check" or
                "vital_signs_physical_classification_check" => "Giá trị thể lực hoặc sinh hiệu nằm ngoài biên sinh lý hợp lý.",
            "ck_station_source" or "ck_station_status" or "ck_station_exempt" or "ck_station_completed" => "Trạng thái hoặc thông tin ký/miễn khám trạm chuyên khoa không hợp lệ.",
            "ck_obs_flag" or "ck_obs_single_value" => "Dữ liệu chỉ số lâm sàng hoặc cờ bất thường không hợp lệ.",
            "ck_diag_source" or "ck_diag_status" or "ck_diag_flag" or "ck_diag_resulted" => "Trạng thái, nguồn chỉ định hoặc kết quả cận lâm sàng không hợp lệ.",
            "ck_case_amendment_dirty" or "ck_case_concluded_at" or "ck_case_valid_until" => "Trạng thái khóa hoặc đính chính hồ sơ khám không hợp lệ.",
            "ck_case_status" or "ck_case_mode" or "ck_case_purpose" or "ck_case_psychiatric_rule" => "Trạng thái, hình thức hoặc mục đích khám của hồ sơ không hợp lệ.",
            "ck_conclusion_override" => "Khi chọn phân loại cuối khác phân loại gợi ý, bắt buộc nhập lý do điều chỉnh (overrideReason).",
            "ck_conclusion_amendment" => "Bản đính chính kết luận (v2+) bắt buộc trỏ về phiên bản trước (supersedesId) và có lý do đính chính tối thiểu 10 ký tự.",
            "conclusion_versions_version_no_check" or "conclusion_versions_suggested_classification_check" or "conclusion_versions_final_classification_check" => "Số phiên bản hoặc phân loại sức khỏe (Loại I–V) trong kết luận không hợp lệ.",
            _ => "Dữ liệu không thỏa mãn ràng buộc nghiệp vụ của cơ sở dữ liệu."
        };

    private static string MapTriggerMessage(string? messageText)
    {
        if (string.IsNullOrWhiteSpace(messageText))
        {
            return "Thao tác bị từ chối do vi phạm quy tắc toàn vẹn dữ liệu.";
        }

        if (messageText.Contains("audit.audit_logs", StringComparison.OrdinalIgnoreCase))
        {
            return "Nhật ký kiểm toán (audit log) là bất biến, không cho phép sửa hoặc xóa.";
        }

        if (messageText.Contains("conclusion_versions is immutable", StringComparison.OrdinalIgnoreCase))
        {
            return "Phiên bản kết luận là bất biến, tuyệt đối không cho phép xóa (DELETE).";
        }

        if (messageText.Contains("only allows transitioning is_current", StringComparison.OrdinalIgnoreCase))
        {
            return "Phiên bản kết luận chỉ cho phép chuyển cờ is_current từ TRUE sang FALSE khi phát hành bản đính chính mới.";
        }

        if (messageText.Contains("Cannot alter historical fields of ksk.conclusion_versions", StringComparison.OrdinalIgnoreCase) ||
            messageText.Contains("conclusion_versions", StringComparison.OrdinalIgnoreCase))
        {
            return "Phiên bản kết luận đã ký là bất biến, không được phép chỉnh sửa nội dung lịch sử hoặc xóa.";
        }

        if (messageText.Contains("template_version", StringComparison.OrdinalIgnoreCase))
        {
            return "Biểu mẫu đã kích hoạt hoặc đã ngừng áp dụng không cho phép sửa cấu trúc. Vui lòng nhân bản sang phiên bản mới.";
        }

        if (messageText.Contains("EXEMPTED", StringComparison.OrdinalIgnoreCase))
        {
            return "Không thể miễn khám trạm chuyên khoa khi đã có dữ liệu chỉ số lâm sàng.";
        }

        if (messageText.Contains("Cannot mark specialty", StringComparison.OrdinalIgnoreCase))
        {
            return "Không thể chuyển nhóm chuyên khoa cha đang có chuyên khoa con thành chuyên khoa lá.";
        }

        if (messageText.Contains("Cannot convert specialty", StringComparison.OrdinalIgnoreCase))
        {
            return "Không thể chuyển chuyên khoa lá thành nhóm chuyên khoa cha khi đã có dữ liệu lâm sàng, biểu mẫu hoặc gói khám tham chiếu.";
        }

        if (messageText.Contains("Parent specialty", StringComparison.OrdinalIgnoreCase))
        {
            return "Chuyên khoa cha phải là nhóm chuyên khoa gốc (isLeaf = false, không có cấp cha).";
        }

        if (messageText.Contains("must reference a leaf specialty", StringComparison.OrdinalIgnoreCase))
        {
            return "Chỉ được phép gắn chuyên khoa lá (isLeaf = true), không được gắn nhóm chuyên khoa cha.";
        }

        if (messageText.Contains("vital_signs when exam_case", StringComparison.OrdinalIgnoreCase))
        {
            return "Không được phép ghi hoặc sửa sinh hiệu khi hồ sơ không ở trạng thái IN_PROGRESS, READY_FOR_CONCLUSION hoặc AMENDED.";
        }

        if (messageText.Contains("station_executions when exam_case", StringComparison.OrdinalIgnoreCase))
        {
            return "Không được phép thay đổi trạm khám khi hồ sơ đã khóa kết luận hoặc đã hủy.";
        }

        if (messageText.Contains("while exam_case", StringComparison.OrdinalIgnoreCase) &&
            messageText.Contains("REGISTERED", StringComparison.OrdinalIgnoreCase))
        {
            return "Không thể bắt đầu khám trạm chuyên khoa khi hồ sơ đang ở trạng thái REGISTERED.";
        }

        if (messageText.Contains("Cannot delete station_executions", StringComparison.OrdinalIgnoreCase))
        {
            return "Không thể xóa trạm khám khi đã bắt đầu thực hiện.";
        }

        if (messageText.Contains("clinical_observations when exam_case", StringComparison.OrdinalIgnoreCase) ||
            messageText.Contains("trg_locked_case", StringComparison.OrdinalIgnoreCase) ||
            messageText.Contains("trg_clinical_obs", StringComparison.OrdinalIgnoreCase))
        {
            return "Không thể ghi nhận chỉ số lâm sàng khi hồ sơ đang ở trạng thái bị khóa hoặc chưa mở khám.";
        }

        if (messageText.Contains("clinical_observations on EXEMPTED station", StringComparison.OrdinalIgnoreCase))
        {
            return "Không thể ghi nhận chỉ số lâm sàng trên trạm khám đã được miễn khám (EXEMPTED).";
        }

        if (messageText.Contains("does not belong to station specialty", StringComparison.OrdinalIgnoreCase))
        {
            return "Tham số lâm sàng không thuộc chuyên khoa hoặc phiên bản biểu mẫu của trạm khám.";
        }

        if (messageText.Contains("restricted to gender", StringComparison.OrdinalIgnoreCase))
        {
            return "Tham số lâm sàng không áp dụng cho giới tính của người khám.";
        }

        if (messageText.Contains("Observation value column does not match", StringComparison.OrdinalIgnoreCase))
        {
            return "Giá trị nhập vào không khớp kiểu dữ liệu (NUMERIC/TEXT/BOOLEAN/ENUM) của tham số.";
        }

        if (messageText.Contains("out of valid bounds", StringComparison.OrdinalIgnoreCase))
        {
            return "Giá trị số nằm ngoài ngưỡng hợp lệ [valid_min, valid_max] của tham số.";
        }

        if (messageText.Contains("ENUM value_code", StringComparison.OrdinalIgnoreCase))
        {
            return "Mã lựa chọn ENUM không nằm trong danh sách cho phép của tham số.";
        }

        return "Thao tác bị từ chối bởi quy tắc toàn vẹn dữ liệu của hệ thống.";
    }
}
