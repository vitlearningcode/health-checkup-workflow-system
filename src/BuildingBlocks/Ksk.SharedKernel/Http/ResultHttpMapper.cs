using System.Diagnostics;
using Ksk.SharedKernel.Results;
using Microsoft.AspNetCore.Http;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace Ksk.SharedKernel.Http;

/// <summary>
/// Maps <see cref="Result"/> and <see cref="Result{TValue}"/> instances to RFC 7807 <see cref="IResult"/> responses
/// consistently across all Modular Monolith modules.
/// </summary>
public static class ResultHttpMapper
{
    public static IResult ToHttpResult(this Result result, HttpContext httpContext)
    {
        return result.IsSuccess
            ? HttpResults.NoContent()
            : ToProblemResult(result.Error, httpContext);
    }

    public static IResult ToHttpResult<TValue>(this Result<TValue> result, HttpContext httpContext)
    {
        return result.IsSuccess
            ? HttpResults.Ok(result.Value)
            : ToProblemResult(result.Error, httpContext);
    }

    public static IResult ToCreatedHttpResult<TValue>(
        this Result<TValue> result,
        Func<TValue, string> uriFactory,
        HttpContext httpContext)
    {
        return result.IsSuccess
            ? HttpResults.Created(uriFactory(result.Value), result.Value)
            : ToProblemResult(result.Error, httpContext);
    }

    public static IResult ToProblemResult(Error error, HttpContext httpContext)
    {
        var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        if (error.Type == ErrorType.Validation && error.ValidationErrors is not null)
        {
            return HttpResults.ValidationProblem(
                errors: new Dictionary<string, string[]>(error.ValidationErrors, StringComparer.Ordinal),
                detail: error.Message,
                title: "Dữ liệu không hợp lệ",
                statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?>
                {
                    ["code"] = error.Code,
                    ["traceId"] = traceId
                });
        }

        var (statusCode, title) = error.Type switch
        {
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "Dữ liệu không hợp lệ"),
            ErrorType.Unauthorized => (StatusCodes.Status401Unauthorized, "Chưa xác thực"),
            ErrorType.Forbidden => (StatusCodes.Status403Forbidden, "Không có quyền thực hiện"),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "Không tìm thấy tài nguyên"),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "Xung đột dữ liệu"),
            ErrorType.Unprocessable => (StatusCodes.Status422UnprocessableEntity, "Vi phạm quy tắc nghiệp vụ"),
            _ => (StatusCodes.Status500InternalServerError, "Lỗi hệ thống")
        };

        return HttpResults.Problem(
            title: title,
            detail: error.Message,
            statusCode: statusCode,
            extensions: new Dictionary<string, object?>
            {
                ["code"] = error.Code,
                ["traceId"] = traceId
            });
    }
}
