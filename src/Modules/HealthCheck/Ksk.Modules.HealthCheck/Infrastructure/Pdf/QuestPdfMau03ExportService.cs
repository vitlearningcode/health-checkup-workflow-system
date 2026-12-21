using System.Globalization;
using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Application.Reporting.Pdf;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.Iam.Contracts;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Ksk.Modules.HealthCheck.Infrastructure.Pdf;

internal sealed class QuestPdfMau03ExportService : IMau03PdfExportService
{
    private const string PrimaryHex = "#0F172A";
    private const string AccentHex = "#0F766E";
    private const string BorderHex = "#CBD5E1";
    private const string MutedHex = "#475569";
    private const string HeaderBgHex = "#F1F5F9";
    private const string SupersededRedHex = "#B91C1C";
    private const string AmendmentAmberHex = "#B45309";

    private static readonly (string Label, Func<PersonalMedicalChecklistDto, bool> Selector)[] MedicalQuestions =
    [
        ("1. Có bệnh hay bị thương trong 5 năm qua", c => c.Q01IllnessOrInjury5Y),
        ("2. Có bệnh thần kinh hay bị thương ở đầu", c => c.Q02NeuroOrHeadInjury),
        ("3. Bệnh mắt hoặc giảm thị lực (trừ đeo kính)", c => c.Q03EyeDiseaseOrLowVision),
        ("4. Bệnh ở tai, giảm sức nghe hoặc thăng bằng", c => c.Q04EarHearingBalance),
        ("5. Bệnh tim hoặc nhồi máu cơ tim", c => c.Q05HeartDiseaseMi),
        ("6. Phẫu thuật/can thiệp tim mạch", c => c.Q06CardiacSurgeryIntervention),
        ("7. Tăng huyết áp", c => c.Q07Hypertension),
        ("8. Khó thở", c => c.Q08Dyspnea),
        ("9. Bệnh phổi, hen, khí phế thũng, VPQ mạn", c => c.Q09LungAsthmaCopdBronchitis),
        ("10. Bệnh thận, lọc máu", c => c.Q10KidneyDialysis),
        ("11. Nghiện rượu", c => c.Q11AlcoholAddiction),
        ("12. Đái tháo đường hoặc tăng đường huyết", c => c.Q12DiabetesHyperglycemia),
        ("13. Bệnh tâm thần", c => c.Q13PsychiatricDisorder),
        ("14. Mất ý thức, rối loạn ý thức", c => c.Q14ConsciousnessDisorder),
        ("15. Ngất, chóng mặt", c => c.Q15SyncopeDizziness),
        ("16. Bệnh tiêu hóa", c => c.Q16DigestiveDisease),
        ("17. Rối loạn giấc ngủ, ngừng thở khi ngủ", c => c.Q17SleepDisorderApnea),
        ("18. Tai biến mạch máu não hoặc liệt", c => c.Q18StrokeParalysis),
        ("19. Bệnh hoặc tổn thương cột sống", c => c.Q19SpineDiseaseInjury),
        ("20. Sử dụng rượu bia thường xuyên", c => c.Q20FrequentAlcoholUse),
        ("21. Sử dụng ma túy và chất gây nghiện", c => c.Q21DrugSubstanceUse),
        ("22. Bệnh khác", c => c.Q22OtherDisease)
    ];

    static QuestPdfMau03ExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] GenerateMau03Pdf(Mau03PdfExportModel model)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.4f, Unit.Centimetre);
                page.PageColor(Colors.White);
                // Uses QuestPDF bundled Lato archive (works identically on Windows and Linux CI).
                page.DefaultTextStyle(x => x.FontFamily("Lato").FontSize(8.5f).FontColor(PrimaryHex).LineHeight(1.22f));

                if (!model.TargetVersion.IsCurrent)
                {
                    page.Background().AlignCenter().AlignMiddle().Rotate(-28).Text(
                        "BẢN LƯU ĐÃ ĐƯỢC THAY THẾ BỞI PHIÊN BẢN MỚI HƠN")
                        .FontSize(22)
                        .Bold()
                        .FontColor("#FCA5A5");
                }

                page.Header().Column(header => ComposeHeader(header, model));
                page.Content().PaddingTop(6).Column(col => ComposeBody(col, model));
                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span($"Hồ sơ: {model.ExamCase.CaseCode}  |  Phiên bản: v{model.TargetVersion.VersionNo}  |  Trang ").FontSize(7.5f).FontColor(MutedHex);
                    text.CurrentPageNumber().FontSize(7.5f).FontColor(MutedHex);
                    text.Span(" / ").FontSize(7.5f).FontColor(MutedHex);
                    text.TotalPages().FontSize(7.5f).FontColor(MutedHex);
                });
            });
        });

        return document.GeneratePdf();
    }

    private static void ComposeHeader(ColumnDescriptor col, Mau03PdfExportModel model)
    {
        col.Item().Row(row =>
        {
            row.RelativeItem(5).Column(left =>
            {
                left.Item().AlignCenter().Text("SỞ Y TẾ TỈNH AN GIANG").FontSize(8).SemiBold();
                left.Item().AlignCenter().Text("BỆNH VIỆN / PHÒNG KHÁM ĐA KHOA KSK").FontSize(8.5f).Bold();
                left.Item().AlignCenter().PaddingTop(1).Text($"Số hồ sơ: {model.ExamCase.CaseCode}").FontSize(8).SemiBold().FontColor(AccentHex);
            });

            row.RelativeItem(7).Column(right =>
            {
                right.Item().AlignCenter().Text("CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM").FontSize(8.5f).Bold();
                right.Item().AlignCenter().Text("Độc lập - Tự do - Hạnh phúc").FontSize(8.5f).Bold();
                right.Item().AlignCenter().PaddingTop(1).LineHorizontal(0.8f).LineColor(PrimaryHex);
            });
        });

        col.Item().PaddingTop(6).AlignCenter().Text("GIẤY KHÁM SỨC KHỎE").FontSize(13.5f).Bold();
        col.Item().AlignCenter().Text("(Mẫu số 03 — Phụ lục XXIV ban hành kèm theo Thông tư 25/2026/TT-BYT)").FontSize(7.8f).Italic().FontColor(MutedHex);

        if (!model.TargetVersion.IsCurrent)
        {
            col.Item().PaddingTop(4).Border(0.8f).BorderColor(SupersededRedHex).Background("#FEF2F2").Padding(4)
                .AlignCenter().Text("BẢN LƯU ĐÃ ĐƯỢC THAY THẾ BỞI PHIÊN BẢN MỚI HƠN")
                .FontSize(8.2f).Bold().FontColor(SupersededRedHex);
        }
        else if (model.TargetVersion.VersionNo > 1)
        {
            col.Item().PaddingTop(4).Border(0.8f).BorderColor(AmendmentAmberHex).Background("#FFFBEB").Padding(4)
                .AlignCenter().Text($"BẢN ĐÍNH CHÍNH (v{model.TargetVersion.VersionNo})")
                .FontSize(8.2f).Bold().FontColor(AmendmentAmberHex);
        }
        else
        {
            col.Item().PaddingTop(2).AlignCenter().Text($"Phiên bản kết luận: v{model.TargetVersion.VersionNo} (Bản hiện hành)")
                .FontSize(7.6f).FontColor(AccentHex);
        }
    }

    private static void ComposeBody(ColumnDescriptor col, Mau03PdfExportModel model)
    {
        ComposePatientSnapshotSection(col, model);
        ComposeMedicalHistorySection(col, model.MedicalHistory);
        ComposeVitalSignsSection(col, model);
        ComposeClinicalStationsSection(col, model);
        ComposeDiagnosticsSection(col, model.DiagnosticOrders, model.Practitioners);
        ComposeConclusionSection(col, model);
    }

    private static void ComposePatientSnapshotSection(ColumnDescriptor col, Mau03PdfExportModel model)
    {
        var p = model.PatientSnapshot;
        var address = string.Join(", ", new[] { p.CurrentStreetAddress, p.CurrentWard, p.CurrentProvince }
            .Where(s => !string.IsNullOrWhiteSpace(s)));
        var genderVi = p.Gender == PatientGenders.Female ? "Nữ" : "Nam";

        col.Item().PaddingTop(4).Element(c => SectionHeading(c, "I. THÔNG TIN HÀNH CHÍNH (Dữ liệu đóng băng tại thời điểm khóa sổ)"));

        col.Item().PaddingTop(3).Row(row =>
        {
            row.ConstantItem(78).Height(104).Border(0.8f).BorderColor(BorderHex).Background("#F8FAFC")
                .AlignCenter().AlignMiddle().Column(photo =>
                {
                    photo.Item().AlignCenter().Text("ẢNH 4 x 6 cm").FontSize(7.5f).Bold().FontColor(MutedHex);
                    photo.Item().AlignCenter().Text("(Đóng dấu giáp lai)").FontSize(6.5f).Italic().FontColor(MutedHex);
                });

            row.RelativeItem().PaddingLeft(10).Column(info =>
            {
                info.Item().Text(t =>
                {
                    t.Span("Họ và tên: ").SemiBold();
                    t.Span(p.FullName.ToUpperInvariant()).Bold();
                    t.Span("     Giới tính: ").SemiBold();
                    t.Span(genderVi);
                });
                info.Item().PaddingTop(2).Text(t =>
                {
                    t.Span("Ngày sinh: ").SemiBold();
                    t.Span(p.DateOfBirth.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
                    t.Span("     Dân tộc: ").SemiBold();
                    t.Span(p.Ethnicity ?? "—");
                    t.Span("     Nhóm máu: ").SemiBold();
                    t.Span(p.BloodType ?? "—");
                });
                info.Item().PaddingTop(2).Text(t =>
                {
                    t.Span($"{p.CitizenIdType}: ").SemiBold();
                    t.Span(p.CitizenId);
                    t.Span("     Ngày cấp: ").SemiBold();
                    t.Span(p.CitizenIdIssuedDate?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? "—");
                });
                info.Item().PaddingTop(2).Text(t =>
                {
                    t.Span("Nơi cấp: ").SemiBold();
                    t.Span(p.CitizenIdIssuedPlace ?? "—");
                });
                info.Item().PaddingTop(2).Text(t =>
                {
                    t.Span("Chỗ ở hiện tại (2 cấp): ").SemiBold();
                    t.Span(string.IsNullOrWhiteSpace(address) ? "—" : address);
                });
                info.Item().PaddingTop(2).Text(t =>
                {
                    t.Span("Điện thoại: ").SemiBold();
                    t.Span(p.PhoneNumber ?? "—");
                    t.Span("     Nghề nghiệp: ").SemiBold();
                    t.Span(p.Occupation ?? "—");
                });
                info.Item().PaddingTop(2).Text(t =>
                {
                    t.Span("Nơi công tác / học tập: ").SemiBold();
                    t.Span(p.WorkplaceName ?? "—");
                });
                info.Item().PaddingTop(2).Text(t =>
                {
                    t.Span("Lý do / Mục đích khám: ").SemiBold();
                    t.Span(model.ExamCase.ExamReason ?? model.ExamCase.PurposeType);
                });
            });
        });
    }

    private static void ComposeMedicalHistorySection(ColumnDescriptor col, MedicalHistoryPayloadDto history)
    {
        col.Item().PaddingTop(8).Element(c => SectionHeading(c, "II. TIỀN SỬ BỆNH TẬT (22 câu hỏi theo Mẫu số 03)"));

        col.Item().PaddingTop(2).Text(t =>
        {
            t.Span("1. Tiền sử gia đình: ").SemiBold();
            t.Span(history.FamilyHistory.HasDisease
                ? $"Có ({history.FamilyHistory.Details ?? "Không ghi rõ"})"
                : "Không ghi nhận bệnh lý gia đình đặc biệt.");
        });

        col.Item().PaddingTop(3).Table(table =>
        {
            table.ColumnsDefinition(cols =>
            {
                cols.RelativeColumn(5);
                cols.ConstantColumn(28);
                cols.RelativeColumn(5);
                cols.ConstantColumn(28);
            });

            var checklist = history.PersonalChecklist;
            for (var i = 0; i < 11; i++)
            {
                var left = MedicalQuestions[i];
                var right = MedicalQuestions[i + 11];
                var leftChecked = left.Selector(checklist);
                var rightChecked = right.Selector(checklist);

                table.Cell().Element(CellStyle).Text(left.Label).FontSize(7.5f);
                table.Cell().Element(CellStyle).AlignCenter().AlignMiddle().Element(c => RenderCheckboxText(c, leftChecked));

                table.Cell().Element(CellStyle).Text(right.Label).FontSize(7.5f);
                table.Cell().Element(CellStyle).AlignCenter().AlignMiddle().Element(c => RenderCheckboxText(c, rightChecked));
            }
        });

        if (!string.IsNullOrWhiteSpace(history.OtherDiseaseDetails) || history.CurrentTreatment.IsUnderTreatment || !string.IsNullOrWhiteSpace(history.ObstetricHistory))
        {
            col.Item().PaddingTop(2).Text(t =>
            {
                t.DefaultTextStyle(s => s.FontSize(7.8f));
                if (!string.IsNullOrWhiteSpace(history.OtherDiseaseDetails))
                {
                    t.Span("Chi tiết bệnh khác: ").SemiBold();
                    t.Span($"{history.OtherDiseaseDetails}. ");
                }

                if (history.CurrentTreatment.IsUnderTreatment)
                {
                    t.Span("Đang điều trị: ").SemiBold();
                    t.Span($"{history.CurrentTreatment.Details ?? "Có"}. ");
                }

                if (!string.IsNullOrWhiteSpace(history.ObstetricHistory))
                {
                    t.Span("Tiền sử sản phụ khoa: ").SemiBold();
                    t.Span(history.ObstetricHistory);
                }
            });
        }
    }

    private static void ComposeVitalSignsSection(ColumnDescriptor col, Mau03PdfExportModel model)
    {
        col.Item().PaddingTop(8).Element(c => SectionHeading(c, "III. KHÁM THỂ LỰC & SINH HIỆU"));

        var v = model.ExamCase.VitalSign;
        if (v is null)
        {
            col.Item().PaddingTop(2).Text("Không yêu cầu đo thể lực / chưa có bản ghi sinh hiệu.").Italic().FontColor(MutedHex);
            return;
        }

        var bmi = v.Bmi ?? VitalSign.CalculateBmi(v.HeightCm, v.WeightKg);
        var bp = v.SystolicBp.HasValue && v.DiastolicBp.HasValue ? $"{v.SystolicBp}/{v.DiastolicBp} mmHg" : "—";

        col.Item().PaddingTop(3).Table(table =>
        {
            table.ColumnsDefinition(cols =>
            {
                cols.RelativeColumn();
                cols.RelativeColumn();
                cols.RelativeColumn();
                cols.RelativeColumn();
                cols.RelativeColumn();
            });

            table.Cell().Element(HeaderCell).Text("Chiều cao").FontSize(7.5f).Bold();
            table.Cell().Element(HeaderCell).Text("Cân nặng / BMI").FontSize(7.5f).Bold();
            table.Cell().Element(HeaderCell).Text("Mạch").FontSize(7.5f).Bold();
            table.Cell().Element(HeaderCell).Text("Huyết áp").FontSize(7.5f).Bold();
            table.Cell().Element(HeaderCell).Text("Phân loại thể lực").FontSize(7.5f).Bold();

            table.Cell().Element(CellStyle).Text(v.HeightCm.HasValue ? $"{v.HeightCm:0.0} cm" : "—");
            table.Cell().Element(CellStyle).Text(v.WeightKg.HasValue
                ? $"{v.WeightKg:0.0} kg" + (bmi.HasValue ? $" (BMI {bmi:0.0})" : string.Empty)
                : "—");
            table.Cell().Element(CellStyle).Text(v.PulseRate.HasValue ? $"{v.PulseRate} l/p" : "—");
            table.Cell().Element(CellStyle).Text(bp);
            table.Cell().Element(CellStyle).Text(FormatClassification(v.PhysicalClassification)).Bold();
        });
    }

    private static void ComposeClinicalStationsSection(ColumnDescriptor col, Mau03PdfExportModel model)
    {
        col.Item().PaddingTop(8).Element(c => SectionHeading(c, "IV. KHÁM LÂM SÀNG"));

        var orderedStations = model.ExamCase.Stations
            .OrderBy(s =>
            {
                model.Specialties.TryGetValue(s.SpecialtyId, out var spec);
                return spec?.DisplayOrder ?? 999;
            })
            .ThenBy(s =>
            {
                model.Specialties.TryGetValue(s.SpecialtyId, out var spec);
                return spec?.Code ?? string.Empty;
            }, StringComparer.Ordinal)
            .ToList();

        var internalStations = orderedStations
            .Where(s =>
            {
                if (!model.Specialties.TryGetValue(s.SpecialtyId, out var spec))
                {
                    return false;
                }

                return spec.Code.StartsWith("NOI_", StringComparison.OrdinalIgnoreCase);
            })
            .ToList();

        var standaloneStations = orderedStations
            .Except(internalStations)
            .ToList();

        col.Item().PaddingTop(3).Table(table =>
        {
            table.ColumnsDefinition(cols =>
            {
                cols.RelativeColumn(2.6f);
                cols.RelativeColumn(4.8f);
                cols.RelativeColumn(1.2f);
                cols.RelativeColumn(2.4f);
            });

            table.Header(h =>
            {
                h.Cell().Element(HeaderCell).Text("Chuyên khoa").FontSize(7.5f).Bold();
                h.Cell().Element(HeaderCell).Text("Nội dung khám / Kết luận").FontSize(7.5f).Bold();
                h.Cell().Element(HeaderCell).AlignCenter().Text("Phân loại").FontSize(7.5f).Bold();
                h.Cell().Element(HeaderCell).Text("Bác sĩ / GPHN").FontSize(7.5f).Bold();
            });

            if (internalStations.Count > 0)
            {
                table.Cell().ColumnSpan(4).Element(GroupCell).Text("1. Nội khoa (a–h)").FontSize(8).Bold();
                foreach (var st in internalStations)
                {
                    RenderStationRow(table, st, model);
                }
            }

            if (standaloneStations.Count > 0)
            {
                table.Cell().ColumnSpan(4).Element(GroupCell).Text("2. Các chuyên khoa độc lập").FontSize(8).Bold();
                foreach (var st in standaloneStations)
                {
                    RenderStationRow(table, st, model);
                }
            }
        });
    }

    private static void RenderStationRow(TableDescriptor table, StationExecution station, Mau03PdfExportModel model)
    {
        model.Specialties.TryGetValue(station.SpecialtyId, out var spec);
        PractitionerLookupDto? doctor = null;
        if (station.PractitionerId.HasValue)
        {
            model.Practitioners.TryGetValue(station.PractitionerId.Value, out doctor);
        }

        var specName = spec?.Name ?? station.SpecialtyId.ToString();
        string bodyText;
        if (station.Status == StationStatuses.Exempted)
        {
            bodyText = $"Miễn khám — Lý do: {station.ExemptionReason ?? "Không ghi rõ"}";
        }
        else
        {
            var obsLines = station.Observations
                .Select(o =>
                {
                    model.ParameterDefs.TryGetValue(o.ParameterDefId, out var def);
                    var val = o.ValueNumeric.HasValue
                        ? $"{o.ValueNumeric.Value.ToString("0.####", CultureInfo.InvariantCulture)} {def?.Unit}".Trim()
                        : o.ValueText ?? o.ValueCode ?? (o.ValueBool.HasValue ? (o.ValueBool.Value ? "Có" : "Không") : string.Empty);
                    var flagSuffix = o.AbnormalFlag != ClinicalAbnormalFlags.Normal ? $" [{o.AbnormalFlag}]" : string.Empty;
                    return $"{def?.ParamName ?? "Chỉ số"}: {val}{flagSuffix}";
                })
                .ToList();

            var conclusionPart = string.IsNullOrWhiteSpace(station.SpecialtyConclusion)
                ? string.Empty
                : $"Kết luận: {station.SpecialtyConclusion}";

            bodyText = string.Join("; ", obsLines.Concat(string.IsNullOrEmpty(conclusionPart) ? [] : [conclusionPart]));
            if (string.IsNullOrWhiteSpace(bodyText))
            {
                bodyText = "—";
            }
        }

        var classText = station.Status == StationStatuses.Exempted
            ? "Miễn khám"
            : FormatClassification(station.SpecialtyClassification);

        var docText = doctor is null
            ? "—"
            : $"{doctor.FullName}\nGPHN: {doctor.LicenseNumber}";

        table.Cell().Element(CellStyle).Text(specName).FontSize(7.6f).SemiBold();
        table.Cell().Element(CellStyle).Text(bodyText).FontSize(7.3f);
        table.Cell().Element(CellStyle).AlignCenter().Text(classText).FontSize(7.5f).SemiBold();
        table.Cell().Element(CellStyle).Text(docText).FontSize(7.2f);
    }

    private static void ComposeDiagnosticsSection(
        ColumnDescriptor col,
        IReadOnlyList<DiagnosticOrderSummaryDto> orders,
        IReadOnlyDictionary<Guid, PractitionerLookupDto> practitioners)
    {
        var active = orders.Where(o => o.Status != "CANCELLED").ToList();
        col.Item().PaddingTop(8).Element(c => SectionHeading(c, "V. KHÁM CẬN LÂM SÀNG (Xét nghiệm & Chẩn đoán hình ảnh)"));

        if (active.Count == 0)
        {
            col.Item().PaddingTop(2).Text("Không có chỉ định cận lâm sàng.").Italic().FontColor(MutedHex);
            return;
        }

        col.Item().PaddingTop(3).Table(table =>
        {
            table.ColumnsDefinition(cols =>
            {
                cols.RelativeColumn(3.2f);
                cols.RelativeColumn(2.6f);
                cols.RelativeColumn(2.2f);
                cols.RelativeColumn(1.2f);
                cols.RelativeColumn(1.8f);
            });

            table.Header(h =>
            {
                h.Cell().Element(HeaderCell).Text("Tên xét nghiệm / CLS").FontSize(7.5f).Bold();
                h.Cell().Element(HeaderCell).Text("Kết quả").FontSize(7.5f).Bold();
                h.Cell().Element(HeaderCell).Text("Khoảng tham chiếu").FontSize(7.5f).Bold();
                h.Cell().Element(HeaderCell).AlignCenter().Text("Đánh giá").FontSize(7.5f).Bold();
                h.Cell().Element(HeaderCell).Text("Người trả KQ").FontSize(7.5f).Bold();
            });

            foreach (var order in active)
            {
                var resultStr = order.ResultNumeric.HasValue
                    ? $"{order.ResultNumeric.Value.ToString("0.####", CultureInfo.InvariantCulture)} {order.UnitSnapshot}".Trim()
                    : !string.IsNullOrWhiteSpace(order.ResultText)
                        ? order.ResultText
                        : order.Status == "ORDERED" ? "Chờ kết quả" : "—";

                var evalStr = order.Status != "RESULTED"
                    ? order.Status
                    : order.AbnormalFlag == "NORMAL" ? "Bình thường" : order.AbnormalFlag;

                PractitionerLookupDto? tech = null;
                if (order.ResultedBy.HasValue)
                {
                    practitioners.TryGetValue(order.ResultedBy.Value, out tech);
                }

                table.Cell().Element(CellStyle).Text(order.ServiceNameSnapshot).FontSize(7.3f);
                table.Cell().Element(CellStyle).Text(resultStr).FontSize(7.3f);
                table.Cell().Element(CellStyle).Text(order.RefRangeSnapshot ?? "—").FontSize(7.2f);
                table.Cell().Element(CellStyle).AlignCenter().Text(evalStr).FontSize(7.2f).SemiBold()
                    .FontColor(order.AbnormalFlag != "NORMAL" ? SupersededRedHex : PrimaryHex);
                table.Cell().Element(CellStyle).Text(tech?.FullName ?? "—").FontSize(7.2f);
            }
        });
    }

    private static void ComposeConclusionSection(ColumnDescriptor col, Mau03PdfExportModel model)
    {
        var v = model.TargetVersion;
        model.Practitioners.TryGetValue(v.ConcludedBy, out var concludingDoc);

        col.Item().PaddingTop(8).Element(c => SectionHeading(c, "VI. KẾT LUẬN"));

        col.Item().PaddingTop(3).Border(0.8f).BorderColor(BorderHex).Padding(6).Column(box =>
        {
            var isOnDemand = string.Equals(model.ExamCase.PurposeType, ExamPurposeTypes.OnDemand, StringComparison.OrdinalIgnoreCase);
            box.Item().Text(t =>
            {
                t.Span("1. Phân loại sức khỏe: ").Bold();
                t.Span(isOnDemand
                    ? "Không áp dụng phân loại tổng quát Loại I–V (Khám theo yêu cầu — ON_DEMAND)"
                    : FormatClassification(v.FinalClassification)).Bold().FontColor(AccentHex);
            });

            if (v.SuggestedClassification.HasValue && v.FinalClassification.HasValue && v.SuggestedClassification != v.FinalClassification)
            {
                box.Item().PaddingTop(2).Text($"(Hệ thống gợi ý: {FormatClassification(v.SuggestedClassification)} — Lý do điều chỉnh: {v.OverrideReason})")
                    .FontSize(7.5f).Italic().FontColor(MutedHex);
            }

            box.Item().PaddingTop(3).Text(t =>
            {
                t.Span("2. Các bệnh, tật hiện có: ").SemiBold();
                t.Span(string.IsNullOrWhiteSpace(v.CurrentDiseasesSummary) ? "Hiện tại chưa phát hiện bệnh lý bất thường." : v.CurrentDiseasesSummary);
            });

            box.Item().PaddingTop(2).Text(t =>
            {
                t.Span("3. Đề nghị / Khuyến nghị: ").SemiBold();
                t.Span(string.IsNullOrWhiteSpace(v.Recommendations) ? "Theo dõi sức khỏe định kỳ." : v.Recommendations);
            });

            if (v.VersionNo > 1 && !string.IsNullOrWhiteSpace(v.AmendmentReason))
            {
                box.Item().PaddingTop(2).Text(t =>
                {
                    t.Span($"4. Lý do đính chính (v{v.VersionNo}): ").SemiBold().FontColor(AmendmentAmberHex);
                    t.Span(v.AmendmentReason).FontColor(AmendmentAmberHex);
                });
            }

            if (model.ExamCase.ValidUntilDate.HasValue)
            {
                box.Item().PaddingTop(2).Text(t =>
                {
                    t.Span("Giá trị sử dụng đến ngày: ").SemiBold();
                    t.Span(model.ExamCase.ValidUntilDate.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
                });
            }
        });

        col.Item().PaddingTop(10).Row(row =>
        {
            row.RelativeItem(5);
            row.RelativeItem(5).AlignCenter().Column(sig =>
            {
                var dateLocal = v.ConcludedAt.ToOffset(TimeSpan.FromHours(7));
                sig.Item().AlignCenter().Text($"Ngày {dateLocal.Day:00} tháng {dateLocal.Month:00} năm {dateLocal.Year}")
                    .FontSize(8.2f).Italic();
                sig.Item().AlignCenter().PaddingTop(2).Text("NGƯỜI KẾT LUẬN").FontSize(8.8f).Bold();
                sig.Item().AlignCenter().Text("(Ký, ghi rõ họ tên và đóng dấu)").FontSize(7.4f).Italic().FontColor(MutedHex);
                sig.Item().Height(36);
                sig.Item().AlignCenter().Text(concludingDoc?.FullName ?? "Bác sĩ Kết luận").FontSize(8.6f).Bold();
                if (concludingDoc is not null)
                {
                    sig.Item().AlignCenter().Text($"{concludingDoc.ProfessionalTitle} — GPHN: {concludingDoc.LicenseNumber}")
                        .FontSize(7.5f).FontColor(MutedHex);
                }
            });
        });
    }

    private static void SectionHeading(IContainer container, string text) =>
        container.Background(HeaderBgHex).PaddingVertical(3).PaddingHorizontal(6)
            .BorderLeft(2.5f).BorderColor(AccentHex)
            .Text(text).FontSize(8.4f).Bold().FontColor(PrimaryHex);

    private static IContainer HeaderCell(IContainer container) =>
        container.Background("#E2E8F0").Border(0.5f).BorderColor(BorderHex).Padding(3);

    private static IContainer GroupCell(IContainer container) =>
        container.Background("#F8FAFC").Border(0.5f).BorderColor(BorderHex).PaddingVertical(2.5f).PaddingHorizontal(4);

    private static IContainer CellStyle(IContainer container) =>
        container.Border(0.5f).BorderColor(BorderHex).Padding(3);

    private static void RenderCheckboxText(IContainer container, bool isChecked)
    {
        container.Width(10).Height(10).Border(0.8f).BorderColor(isChecked ? AccentHex : PrimaryHex)
            .Background(isChecked ? AccentHex : Colors.White)
            .AlignCenter().AlignMiddle()
            .Text(isChecked ? "X" : string.Empty)
            .FontSize(6.5f).Bold().FontColor(Colors.White);
    }

    private static string FormatClassification(short? value) => value switch
    {
        1 => "Loại I (Rất khỏe)",
        2 => "Loại II (Khỏe)",
        3 => "Loại III (Trung bình)",
        4 => "Loại IV (Yếu)",
        5 => "Loại V (Rất yếu)",
        _ => "Chưa phân loại"
    };
}
