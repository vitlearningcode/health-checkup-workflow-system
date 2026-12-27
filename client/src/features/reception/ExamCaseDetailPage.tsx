import { zodResolver } from '@hookform/resolvers/zod'
import { ArrowLeft, Ban, ClipboardCheck, Download, History, ScrollText } from 'lucide-react'
import { useMemo, useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link, useParams } from 'react-router-dom'
import { useAuth } from '../../app/useAuth'
import { extractApiErrorMessage } from '../../shared/api/problemDetails'
import {
  Alert,
  Badge,
  Button,
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
  EmptyTableState,
  Modal,
  PageLoader,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
  useToast,
} from '../../shared/components/ui'
import {
  AUDIT_LOGS_ALLOWED_ROLES,
  CASE_BILLING_STATUS_LABELS,
  CONCLUSIONS_ALLOWED_ROLES,
  DIAGNOSTIC_CATEGORY_LABELS,
  DIAGNOSTIC_ORDER_STATUS_LABELS,
  EXAM_CASE_STATUS_LABELS,
  EXAM_MODE_LABELS,
  EXAM_PURPOSE_LABELS,
  MAU03_PDF_ALLOWED_ROLES,
  PATIENT_GENDER_LABELS,
  PATIENT_HISTORY_ALLOWED_ROLES,
  STATION_ORDER_SOURCE_LABELS,
  STATION_STATUS_LABELS,
  getBillingStatusBadgeVariant,
  getCitizenIdTypeLabel,
  getDiagnosticOrderStatusBadgeVariant,
  getExamCaseStatusBadgeVariant,
  getStationStatusBadgeVariant,
  type DiagnosticCategory,
} from '../../shared/constants/domain'
import { cn } from '../../shared/utils/cn'
import { formatCurrencyVnd, formatDate, formatDateTime } from '../../shared/utils/format'
import { downloadMau03Pdf } from '../conclusions/api'
import { CaseAuditLogsDrawer } from '../conclusions/components/CaseAuditLogsDrawer'
import { useCancelExamCaseMutation, useExamCaseDetailQuery } from './hooks'
import {
  PERSONAL_HISTORY_QUESTIONS,
  parseGuardianSnapshotJson,
  parseMedicalHistoryJson,
  parsePatientSnapshotJson,
} from './medicalHistoryQuestions'
import {
  cancelExamCaseSchema,
  formatFullAddress,
  type CancelExamCaseFormValues,
} from './schemas'

export function ExamCaseDetailPage() {
  const { id } = useParams<{ id: string }>()
  const { hasAnyRole } = useAuth()
  const toast = useToast()

  const detailQuery = useExamCaseDetailQuery(id)
  const cancelMutation = useCancelExamCaseMutation()

  const [showAllQuestions, setShowAllQuestions] = useState(false)
  const [isCancelOpen, setIsCancelOpen] = useState(false)
  const [isAuditOpen, setIsAuditOpen] = useState(false)
  const [isDownloadingPdf, setIsDownloadingPdf] = useState(false)
  const [cancelError, setCancelError] = useState<string | null>(null)

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<CancelExamCaseFormValues>({
    resolver: zodResolver(cancelExamCaseSchema),
    defaultValues: { cancelReason: '' },
  })

  const examCase = detailQuery.data

  const snapshot = useMemo(
    () => parsePatientSnapshotJson(examCase?.patientSnapshotJson),
    [examCase?.patientSnapshotJson],
  )
  const guardian = useMemo(
    () => parseGuardianSnapshotJson(examCase?.guardianSnapshotJson),
    [examCase?.guardianSnapshotJson],
  )
  const history = useMemo(
    () => parseMedicalHistoryJson(examCase?.medicalHistoryJson),
    [examCase?.medicalHistoryJson],
  )

  const positiveQuestions = useMemo(
    () => PERSONAL_HISTORY_QUESTIONS.filter((q) => history.personalChecklist[q.key]),
    [history.personalChecklist],
  )

  if (detailQuery.isLoading) {
    return <PageLoader message="Đang tải chi tiết hồ sơ KSK..." />
  }

  if (detailQuery.isError || !examCase) {
    return (
      <div className="space-y-3">
        <Link
          to="/reception"
          className="inline-flex items-center gap-1 text-xs font-medium text-slate-500 hover:text-[#0F766E]"
        >
          <ArrowLeft className="h-3.5 w-3.5" />
          Quay lại Danh sách hồ sơ
        </Link>
        <Alert variant="error" title="Không tìm thấy hồ sơ khám">
          {extractApiErrorMessage(detailQuery.error)}
        </Alert>
      </div>
    )
  }

  const canCancel =
    hasAnyRole(['RECEPTIONIST', 'ADMIN']) &&
    (examCase.status === 'REGISTERED' || examCase.status === 'IN_PROGRESS')
  const canViewHistory = hasAnyRole(PATIENT_HISTORY_ALLOWED_ROLES)
  const canViewAudit = hasAnyRole(AUDIT_LOGS_ALLOWED_ROLES)
  const canOpenConclusion =
    hasAnyRole(CONCLUSIONS_ALLOWED_ROLES) &&
    (examCase.status === 'READY_FOR_CONCLUSION' ||
      examCase.status === 'AMENDED' ||
      examCase.status === 'CONCLUDED_LOCKED')
  const canDownloadPdf =
    hasAnyRole(MAU03_PDF_ALLOWED_ROLES) && examCase.status === 'CONCLUDED_LOCKED'

  const handleDownloadPdf = async () => {
    setIsDownloadingPdf(true)
    try {
      await downloadMau03Pdf(examCase.id, { caseCode: examCase.caseCode, mode: 'download' })
      toast.success(`Đã tải Giấy KSK (PDF Mẫu 03) của hồ sơ ${examCase.caseCode}.`)
    } catch (err: unknown) {
      toast.error(extractApiErrorMessage(err, 'Không thể tải PDF Giấy khám sức khỏe.'))
    } finally {
      setIsDownloadingPdf(false)
    }
  }

  const handleOpenCancel = () => {
    setCancelError(null)
    reset({ cancelReason: '' })
    setIsCancelOpen(true)
  }

  const onConfirmCancel = async (values: CancelExamCaseFormValues) => {
    setCancelError(null)
    try {
      await cancelMutation.mutateAsync({
        id: examCase.id,
        payload: { cancelReason: values.cancelReason.trim() },
      })
      toast.success(`Đã hủy hồ sơ ${examCase.caseCode}.`)
      setIsCancelOpen(false)
    } catch (err: unknown) {
      setCancelError(extractApiErrorMessage(err, 'Không thể hủy hồ sơ khám.'))
    }
  }

  const questionsToRender = showAllQuestions ? PERSONAL_HISTORY_QUESTIONS : positiveQuestions

  return (
    <div className="space-y-4">
      {/* Header */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <Link
            to="/reception"
            className="inline-flex items-center gap-1 text-xs font-medium text-slate-500 transition-colors hover:text-[#0F766E]"
          >
            <ArrowLeft className="h-3.5 w-3.5" />
            Quay lại Danh sách hồ sơ
          </Link>
          <div className="mt-1 flex flex-wrap items-center gap-2.5">
            <h1 className="font-mono text-xl font-bold tracking-tight text-slate-900">
              {examCase.caseCode}
            </h1>
            <Badge variant={getExamCaseStatusBadgeVariant(examCase.status)} withDot>
              {EXAM_CASE_STATUS_LABELS[examCase.status]}
            </Badge>
            <Badge variant={getBillingStatusBadgeVariant(examCase.billingStatus)} withDot>
              {CASE_BILLING_STATUS_LABELS[examCase.billingStatus]}
            </Badge>
          </div>
          <p className="mt-0.5 text-xs text-slate-500">
            {EXAM_MODE_LABELS[examCase.examMode]} · {EXAM_PURPOSE_LABELS[examCase.purposeType]} ·{' '}
            <span className="font-mono">{examCase.templateFormCode}</span> · Tiếp nhận{' '}
            <span className="font-mono tabular-nums">{formatDateTime(examCase.registeredAt)}</span>
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          {canOpenConclusion && (
            <Link
              to={`/conclusions/${examCase.id}`}
              className="inline-flex h-8 items-center gap-1.5 rounded-md border border-[#0F766E] bg-[#0F766E] px-3 text-[13px] font-medium text-white transition-colors hover:border-[#115E59] hover:bg-[#115E59]"
            >
              <ClipboardCheck className="h-3.5 w-3.5" />
              Mở bàn Kết luận
            </Link>
          )}
          {canDownloadPdf && (
            <Button
              variant="outline"
              size="sm"
              isLoading={isDownloadingPdf}
              leftIcon={<Download className="h-3.5 w-3.5" />}
              onClick={() => void handleDownloadPdf()}
            >
              Tải PDF Mẫu 03
            </Button>
          )}
          {canViewHistory && (
            <Link
              to={`/patients/${examCase.patientId}/history`}
              className="inline-flex h-8 items-center gap-1.5 rounded-md border border-[#E2E8F0] bg-white px-3 text-[13px] font-medium text-slate-700 transition-colors hover:border-slate-300 hover:bg-slate-50 hover:text-slate-900"
            >
              <History className="h-3.5 w-3.5 text-slate-500" />
              Lịch sử KSK
            </Link>
          )}
          {canViewAudit && (
            <Button
              variant="outline"
              size="sm"
              leftIcon={<ScrollText className="h-3.5 w-3.5" />}
              onClick={() => setIsAuditOpen(true)}
            >
              Nhật ký hồ sơ
            </Button>
          )}
          {canCancel && (
            <Button
              variant="danger"
              size="sm"
              leftIcon={<Ban className="h-3.5 w-3.5" />}
              onClick={handleOpenCancel}
            >
              Hủy hồ sơ
            </Button>
          )}
        </div>
      </div>

      {examCase.status === 'CANCELLED' && examCase.cancelReason && (
        <Alert variant="error" title="Hồ sơ đã bị hủy">
          Lý do hủy: <strong>{examCase.cancelReason}</strong>
        </Alert>
      )}

      {/* Unified 4-cell Summary Strip */}
      <div className="grid grid-cols-1 divide-y divide-slate-200 rounded-md border border-[#E2E8F0] bg-white sm:grid-cols-2 sm:divide-y-0 lg:grid-cols-4 lg:divide-x">
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Giá gói khám</p>
          <p className="mt-1 font-mono text-[15px] font-semibold text-slate-900 tabular-nums">
            {formatCurrencyVnd(examCase.packagePriceSnapshot)}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Chuyên khoa chọn thêm</p>
          <p className="mt-1 font-mono text-[15px] font-semibold text-slate-900 tabular-nums">
            {formatCurrencyVnd(examCase.extraStationsAmount)}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Dịch vụ CLS chọn thêm</p>
          <p className="mt-1 font-mono text-[15px] font-semibold text-slate-900 tabular-nums">
            {formatCurrencyVnd(examCase.extraDiagnosticsAmount)}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Tổng chi phí hồ sơ</p>
          <p className="mt-1 font-mono text-[16px] font-bold text-[#0F766E] tabular-nums">
            {formatCurrencyVnd(examCase.totalAmount)}
          </p>
        </div>
      </div>

      {/* Patient Snapshot + Medical History */}
      <div className="grid grid-cols-1 gap-4 lg:grid-cols-12">
        <Card className="lg:col-span-5">
          <CardHeader>
            <div>
              <CardTitle>Thông tin hành chính</CardTitle>
              <CardDescription>Bản lưu pháp lý tại thời điểm lập hồ sơ</CardDescription>
            </div>
          </CardHeader>
          <CardContent className="p-0">
            {snapshot ? (
              <dl className="divide-y divide-slate-100 text-[13px]">
                <div className="flex items-center justify-between gap-2 px-4 py-2">
                  <dt className="text-slate-500">Họ và tên</dt>
                  <dd className="font-semibold text-slate-900">{snapshot.fullName}</dd>
                </div>
                <div className="flex items-center justify-between gap-2 px-4 py-2">
                  <dt className="text-slate-500">
                    Định danh ({getCitizenIdTypeLabel(snapshot.citizenIdType)})
                  </dt>
                  <dd className="font-mono font-medium text-slate-900 tabular-nums">
                    {snapshot.citizenId}
                  </dd>
                </div>
                <div className="flex items-center justify-between gap-2 px-4 py-2">
                  <dt className="text-slate-500">Ngày sinh / Giới tính</dt>
                  <dd className="font-mono text-xs text-slate-800 tabular-nums">
                    {formatDate(snapshot.dateOfBirth)} · {PATIENT_GENDER_LABELS[snapshot.gender]}
                  </dd>
                </div>
                <div className="flex items-center justify-between gap-2 px-4 py-2">
                  <dt className="text-slate-500">Điện thoại</dt>
                  <dd className="font-mono text-xs text-slate-800 tabular-nums">
                    {snapshot.phoneNumber ?? '—'}
                  </dd>
                </div>
                <div className="px-4 py-2">
                  <dt className="text-xs text-slate-500">Địa chỉ cư trú (2 cấp)</dt>
                  <dd className="mt-0.5 text-[12.5px] text-slate-800">
                    {formatFullAddress(
                      snapshot.currentStreetAddress,
                      snapshot.currentWard,
                      snapshot.currentProvince,
                    )}
                  </dd>
                </div>
                <div className="flex items-center justify-between gap-2 px-4 py-2">
                  <dt className="text-slate-500">Nghề nghiệp / Nơi làm</dt>
                  <dd className="truncate text-right text-xs text-slate-800">
                    {snapshot.occupation ?? '—'}
                    {snapshot.workplaceName ? ` · ${snapshot.workplaceName}` : ''}
                  </dd>
                </div>
                <div className="flex items-center justify-between gap-2 px-4 py-2">
                  <dt className="text-slate-500">Nguồn chi trả</dt>
                  <dd className="text-xs font-medium text-slate-800">
                    {examCase.paymentSource ?? '—'}
                  </dd>
                </div>
                {examCase.servicePackageName && (
                  <div className="flex items-center justify-between gap-2 px-4 py-2">
                    <dt className="text-slate-500">Gói khám</dt>
                    <dd className="truncate text-right text-xs font-medium text-slate-900">
                      {examCase.servicePackageName}
                    </dd>
                  </div>
                )}
                {examCase.examReason && (
                  <div className="px-4 py-2">
                    <dt className="text-xs text-slate-500">Lý do khám</dt>
                    <dd className="mt-0.5 text-xs text-slate-800">{examCase.examReason}</dd>
                  </div>
                )}
                {guardian && (
                  <div className="bg-[#FAFBFC] px-4 py-2.5">
                    <dt className="text-[11px] font-semibold text-slate-500 uppercase">
                      Người giám hộ
                    </dt>
                    <dd className="mt-0.5 text-xs text-slate-800">
                      <strong>{guardian.fullName}</strong> ({guardian.relationship})
                      {guardian.citizenId ? ` · CCCD ${guardian.citizenId}` : ''}
                      {guardian.phoneNumber ? ` · ${guardian.phoneNumber}` : ''}
                    </dd>
                  </div>
                )}
              </dl>
            ) : (
              <p className="p-4 text-xs text-slate-500">Không đọc được snapshot hành chính.</p>
            )}
          </CardContent>
        </Card>

        <Card className="lg:col-span-7">
          <CardHeader>
            <div>
              <CardTitle>Tóm tắt Tiền sử bệnh (22 câu Mẫu số 03)</CardTitle>
              <CardDescription>
                {examCase.historyDeclaredAt
                  ? `Khai báo lúc ${formatDateTime(examCase.historyDeclaredAt)}`
                  : 'Chưa xác nhận khai báo tiền sử (sẽ cập nhật khi Check-in)'}
              </CardDescription>
            </div>
            <Button
              variant="outline"
              size="xs"
              onClick={() => setShowAllQuestions((prev) => !prev)}
            >
              {showAllQuestions ? 'Chỉ xem câu trả lời "Có"' : 'Xem đủ 22 câu hỏi'}
            </Button>
          </CardHeader>
          <CardContent className="space-y-3">
            {/* Family, Treatment, Obstetric */}
            <div className="grid grid-cols-1 gap-2.5 sm:grid-cols-2">
              <div
                className={cn(
                  'rounded-md border px-3 py-2 text-xs',
                  history.familyHistory.hasDisease
                    ? 'border-amber-200 bg-amber-50/70'
                    : 'border-[#E2E8F0] bg-[#FAFBFC]',
                )}
              >
                <p className="font-semibold text-slate-700">Tiền sử gia đình</p>
                <p className="mt-0.5 text-slate-700">
                  {history.familyHistory.hasDisease
                    ? `Có — ${history.familyHistory.details || 'Chưa ghi chi tiết'}`
                    : 'Không'}
                </p>
              </div>

              <div
                className={cn(
                  'rounded-md border px-3 py-2 text-xs',
                  history.currentTreatment.isUnderTreatment
                    ? 'border-amber-200 bg-amber-50/70'
                    : 'border-[#E2E8F0] bg-[#FAFBFC]',
                )}
              >
                <p className="font-semibold text-slate-700">Thuốc / Điều trị hiện tại</p>
                <p className="mt-0.5 text-slate-700">
                  {history.currentTreatment.isUnderTreatment
                    ? `Có — ${history.currentTreatment.details || 'Chưa ghi chi tiết'}`
                    : 'Không'}
                </p>
              </div>
            </div>

            {snapshot?.gender === 'FEMALE' && (
              <div
                className={cn(
                  'rounded-md border px-3 py-2 text-xs',
                  history.obstetricHistory
                    ? 'border-amber-200 bg-amber-50/70'
                    : 'border-[#E2E8F0] bg-[#FAFBFC]',
                )}
              >
                <p className="font-semibold text-slate-700">Tiền sử sản phụ khoa</p>
                <p className="mt-0.5 text-slate-700">
                  {history.obstetricHistory || 'Không ghi nhận'}
                </p>
              </div>
            )}

            {/* 22-question list */}
            <div className="rounded-md border border-[#E2E8F0]">
              <div className="flex items-center justify-between border-b border-[#E2E8F0] bg-[#F8FAFC] px-3 py-2 text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
                <span>Câu hỏi tiền sử bản thân</span>
                <span className="font-mono tabular-nums">
                  {positiveQuestions.length} / 22 mục &ldquo;Có&rdquo;
                </span>
              </div>
              {questionsToRender.length === 0 ? (
                <p className="px-3 py-3 text-xs text-slate-600">
                  Tất cả 22 câu hỏi tiền sử bản thân đều trả lời <strong>Không</strong>.
                </p>
              ) : (
                <ul className="divide-y divide-slate-100">
                  {questionsToRender.map((q) => {
                    const isYes = history.personalChecklist[q.key]
                    return (
                      <li
                        key={q.key}
                        className={cn(
                          'flex items-center justify-between gap-3 px-3 py-2 text-[12.5px]',
                          isYes && 'bg-amber-50/50',
                        )}
                      >
                        <div className="flex min-w-0 items-start gap-2">
                          <span className="shrink-0 font-mono text-[11px] text-slate-400 tabular-nums">
                            {q.index}
                          </span>
                          <span
                            className={cn(
                              isYes ? 'font-medium text-slate-900' : 'text-slate-600',
                            )}
                          >
                            {q.label}
                          </span>
                        </div>
                        <span
                          className={cn(
                            'shrink-0 font-mono text-[11.5px] font-semibold',
                            isYes ? 'text-amber-700' : 'text-slate-400',
                          )}
                        >
                          {isYes ? 'CÓ' : 'Không'}
                        </span>
                      </li>
                    )
                  })}
                </ul>
              )}

              {history.otherDiseaseDetails && (
                <div className="border-t border-[#E2E8F0] bg-amber-50/40 px-3 py-2 text-xs text-slate-800">
                  <strong>Chi tiết bổ sung:</strong> {history.otherDiseaseDetails}
                </div>
              )}
            </div>
          </CardContent>
        </Card>
      </div>

      {/* Stations Table */}
      <Card>
        <CardHeader>
          <div>
            <CardTitle>Danh sách Trạm khám Lâm sàng ({examCase.stations.length})</CardTitle>
            <CardDescription>
              Gồm các chuyên khoa lá trong gói và chuyên khoa chọn thêm / chỉ định bổ sung
            </CardDescription>
          </div>
          <span className="font-mono text-xs text-slate-500">
            Sinh hiệu: {examCase.requiresVitals ? 'Bắt buộc' : 'Tùy chọn'}
          </span>
        </CardHeader>
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead className="w-12">STT</TableHead>
              <TableHead>Chuyên khoa</TableHead>
              <TableHead>Nguồn chỉ định</TableHead>
              <TableHead>Bắt buộc / Miễn khám</TableHead>
              <TableHead className="text-right">Đơn giá</TableHead>
              <TableHead>Trạng thái</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {examCase.stations.length === 0 ? (
              <EmptyTableState
                colSpan={6}
                title="Không có trạm khám lâm sàng"
                description="Hồ sơ này chỉ gồm dịch vụ cận lâm sàng."
              />
            ) : (
              examCase.stations.map((st, idx) => (
                <TableRow key={st.id}>
                  <TableCell className="font-mono text-xs text-slate-400 tabular-nums">
                    {String(idx + 1).padStart(2, '0')}
                  </TableCell>
                  <TableCell>
                    <p className="font-mono text-[11.5px] font-medium text-slate-900">
                      {st.specialtyCode}
                    </p>
                    <p className="text-[13px] text-slate-700">{st.specialtyName}</p>
                  </TableCell>
                  <TableCell className="text-xs text-slate-600">
                    {STATION_ORDER_SOURCE_LABELS[st.orderSource]}
                  </TableCell>
                  <TableCell className="text-xs text-slate-600">
                    {st.isRequired ? 'Bắt buộc' : 'Tùy chọn'}
                    <span className="mx-1.5 text-slate-300">·</span>
                    {st.allowExemption ? 'Cho phép miễn' : 'Không miễn'}
                  </TableCell>
                  <TableCell className="text-right font-mono text-[12.5px] text-slate-900 tabular-nums">
                    {formatCurrencyVnd(st.priceSnapshot)}
                  </TableCell>
                  <TableCell>
                    <Badge variant={getStationStatusBadgeVariant(st.status)} withDot>
                      {STATION_STATUS_LABELS[st.status]}
                    </Badge>
                  </TableCell>
                </TableRow>
              ))
            )}
          </TableBody>
        </Table>
      </Card>

      {/* Diagnostic Orders Table */}
      <Card>
        <CardHeader>
          <div>
            <CardTitle>Danh sách Phiếu Cận lâm sàng ({examCase.diagnosticOrders.length})</CardTitle>
            <CardDescription>
              Ngưỡng tham chiếu và đơn giá đã chụp theo giới tính người khám
            </CardDescription>
          </div>
        </CardHeader>
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead className="w-12">STT</TableHead>
              <TableHead>Dịch vụ CLS</TableHead>
              <TableHead>Nhóm · Nguồn</TableHead>
              <TableHead>Khoảng tham chiếu</TableHead>
              <TableHead className="text-right">Đơn giá</TableHead>
              <TableHead>Trạng thái</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {examCase.diagnosticOrders.length === 0 ? (
              <EmptyTableState
                colSpan={6}
                title="Không có chỉ định cận lâm sàng"
                description="Hồ sơ này không chứa dịch vụ CLS nào."
              />
            ) : (
              examCase.diagnosticOrders.map((ord, idx) => (
                <TableRow key={ord.id}>
                  <TableCell className="font-mono text-xs text-slate-400 tabular-nums">
                    {String(idx + 1).padStart(2, '0')}
                  </TableCell>
                  <TableCell>
                    <p className="font-mono text-[11.5px] font-medium text-slate-900">
                      {ord.serviceCode}
                    </p>
                    <p className="text-[13px] text-slate-700">{ord.serviceNameSnapshot}</p>
                  </TableCell>
                  <TableCell className="text-xs text-slate-600">
                    {DIAGNOSTIC_CATEGORY_LABELS[ord.category as DiagnosticCategory] ?? ord.category}
                    <span className="mx-1.5 text-slate-300">·</span>
                    {STATION_ORDER_SOURCE_LABELS[ord.orderSource]}
                  </TableCell>
                  <TableCell className="font-mono text-[11.5px] text-slate-500">
                    {ord.refRangeSnapshot ?? '—'}
                  </TableCell>
                  <TableCell className="text-right font-mono text-[12.5px] text-slate-900 tabular-nums">
                    {formatCurrencyVnd(ord.priceSnapshot)}
                  </TableCell>
                  <TableCell>
                    <Badge variant={getDiagnosticOrderStatusBadgeVariant(ord.status)} withDot>
                      {DIAGNOSTIC_ORDER_STATUS_LABELS[ord.status]}
                    </Badge>
                  </TableCell>
                </TableRow>
              ))
            )}
          </TableBody>
        </Table>
      </Card>

      {/* Cancel Case Modal */}
      <Modal
        isOpen={isCancelOpen}
        onClose={() => setIsCancelOpen(false)}
        title={`Hủy hồ sơ ${examCase.caseCode}`}
        description="Thao tác hủy hồ sơ sẽ được ghi vào nhật ký hoạt động bất biến."
        size="md"
        preventClose={cancelMutation.isPending}
        footer={
          <>
            <Button
              variant="outline"
              onClick={() => setIsCancelOpen(false)}
              disabled={cancelMutation.isPending}
            >
              Đóng
            </Button>
            <Button
              type="submit"
              form="cancel-exam-case-form"
              variant="danger"
              isLoading={cancelMutation.isPending}
            >
              Xác nhận hủy hồ sơ
            </Button>
          </>
        }
      >
        <form
          id="cancel-exam-case-form"
          onSubmit={handleSubmit(onConfirmCancel)}
          noValidate
          className="space-y-3"
        >
          {cancelError && (
            <Alert variant="error" title="Không thể hủy hồ sơ">
              {cancelError}
            </Alert>
          )}
          <div className="space-y-1">
            <label htmlFor="cancel-reason" className="block text-xs font-semibold text-slate-700">
              Lý do hủy hồ sơ <span className="text-red-600">*</span>
            </label>
            <textarea
              id="cancel-reason"
              rows={3}
              placeholder="Nhập tối thiểu 5 ký tự lý do hủy (VD: Khách hàng đổi lịch khám sang tuần sau)..."
              className="w-full rounded-md border border-[#E2E8F0] bg-white px-3 py-2 text-[13px] text-slate-900 placeholder:text-slate-400 focus:border-[#0F766E] focus:ring-2 focus:ring-[#0F766E]/15 focus:outline-none"
              {...register('cancelReason')}
            />
            {errors.cancelReason && (
              <p className="text-xs font-medium text-red-600">{errors.cancelReason.message}</p>
            )}
          </div>
        </form>
      </Modal>

      <CaseAuditLogsDrawer
        isOpen={isAuditOpen}
        onClose={() => setIsAuditOpen(false)}
        caseId={examCase.id}
        caseCode={examCase.caseCode}
      />
    </div>
  )
}
