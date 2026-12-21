import { Ban, CheckCircle2, RefreshCw, Sparkles } from 'lucide-react'
import { useState } from 'react'
import { useAuth } from '../../../app/useAuth'
import {
  extractApiErrorMessage,
  isConcurrencyConflictError,
} from '../../../shared/api/problemDetails'
import {
  Alert,
  Badge,
  Button,
  Input,
  Modal,
  PageLoader,
  Select,
  useToast,
} from '../../../shared/components/ui'
import {
  CLINICAL_ABNORMAL_FLAGS,
  CLINICAL_ABNORMAL_FLAG_LABELS,
  DIAGNOSTIC_CATEGORY_LABELS,
  DIAGNOSTIC_ORDER_STATUS_LABELS,
  DIAGNOSTIC_RESULT_EDIT_ROLES,
  EXAM_CASE_STATUS_LABELS,
  PATIENT_GENDER_LABELS,
  STATION_ORDER_SOURCE_LABELS,
  getAbnormalFlagBadgeVariant,
  getDiagnosticOrderStatusBadgeVariant,
  getExamCaseStatusBadgeVariant,
  type ClinicalAbnormalFlag,
} from '../../../shared/constants/domain'
import {
  calculateAgeYears,
  formatCurrencyVnd,
  formatDateTime,
} from '../../../shared/utils/format'
import { usePractitionersQuery } from '../../iam/hooks'
import { useDiagnosticOrderDetailQuery, useEnterDiagnosticOrderResultMutation } from '../hooks'
import {
  evaluateNumericDiagnosticFlag,
  getDiagnosticEnumOptions,
  getDiagnosticGenderBounds,
  parsePanelJsonToRows,
  serializeRowsToPanelJson,
} from '../schemas'
import type { DiagnosticOrderDetailDto, PanelJsonMetricRow } from '../types'
import { CancelDiagnosticOrderModal } from './CancelDiagnosticOrderModal'
import { PanelJsonStructuredEditor } from './PanelJsonStructuredEditor'

export function DiagnosticOrderResultDrawer({
  orderId,
  onClose,
}: {
  orderId: string | null
  onClose: () => void
}) {
  const detailQuery = useDiagnosticOrderDetailQuery(orderId)

  if (!orderId) {
    return null
  }

  if (detailQuery.isLoading) {
    return (
      <Modal
        isOpen
        variant="drawer"
        size="xl"
        onClose={onClose}
        title="Chi tiết phiếu Cận lâm sàng"
      >
        <PageLoader message="Đang tải thông tin và ngưỡng tham chiếu phiếu CLS..." />
      </Modal>
    )
  }

  if (detailQuery.isError || !detailQuery.data) {
    return (
      <Modal
        isOpen
        variant="drawer"
        size="xl"
        onClose={onClose}
        title="Chi tiết phiếu Cận lâm sàng"
        footer={
          <Button variant="outline" onClick={onClose}>
            Đóng
          </Button>
        }
      >
        <Alert variant="error" title="Không tải được chi tiết phiếu CLS">
          {extractApiErrorMessage(detailQuery.error)}
        </Alert>
      </Modal>
    )
  }

  const order = detailQuery.data

  return (
    <DiagnosticOrderResultDrawerInner
      key={`${order.orderId}-${order.rowVersion}-${order.status}`}
      order={order}
      onClose={onClose}
      onReloadLatest={async () => {
        await detailQuery.refetch()
      }}
    />
  )
}

function DiagnosticOrderResultDrawerInner({
  order,
  onClose,
  onReloadLatest,
}: {
  order: DiagnosticOrderDetailDto
  onClose: () => void
  onReloadLatest: () => Promise<void>
}) {
  const { isAdmin, practitioner, hasAnyRole } = useAuth()
  const toast = useToast()
  const enterResultMutation = useEnterDiagnosticOrderResultMutation()

  const canEditRole = hasAnyRole(DIAGNOSTIC_RESULT_EDIT_ROLES)
  const isCaseEditable =
    order.caseStatus === 'IN_PROGRESS' ||
    order.caseStatus === 'READY_FOR_CONCLUSION' ||
    order.caseStatus === 'AMENDED'
  const canEdit = canEditRole && order.status !== 'CANCELLED' && isCaseEditable
  const canCancel = order.status === 'ORDERED' && isCaseEditable

  const needsAdminPractitionerPick = canEdit && isAdmin && !practitioner
  const practitionersQuery = usePractitionersQuery(
    { activeOnly: true },
    needsAdminPractitionerPick,
  )

  const [numericText, setNumericText] = useState(
    order.resultNumeric !== null && order.resultNumeric !== undefined
      ? String(order.resultNumeric)
      : '',
  )
  const [textValue, setTextValue] = useState(order.resultText ?? '')
  const [enumValue, setEnumValue] = useState(order.resultText ?? '')
  const [panelRows, setPanelRows] = useState<PanelJsonMetricRow[]>(() =>
    parsePanelJsonToRows(order.resultDetailsJson, order.serviceCode, order.gender),
  )
  const [criticalOverride, setCriticalOverride] = useState(order.abnormalFlag === 'CRITICAL')
  const [manualFlag, setManualFlag] = useState<ClinicalAbnormalFlag>(order.abnormalFlag)
  const [attachmentUrl, setAttachmentUrl] = useState(order.attachmentUrl ?? '')
  const [practitionerId, setPractitionerId] = useState('')
  const [reason, setReason] = useState('')

  const [submitError, setSubmitError] = useState<string | null>(null)
  const [conflictDetected, setConflictDetected] = useState(false)
  const [isReloading, setIsReloading] = useState(false)
  const [showCancelModal, setShowCancelModal] = useState(false)

  const parsedNumeric =
    numericText.trim() === '' ? null : Number(numericText.trim().replace(',', '.'))
  const validNumeric =
    parsedNumeric !== null && Number.isFinite(parsedNumeric) ? parsedNumeric : null

  const numericLiveFlag = evaluateNumericDiagnosticFlag(order, validNumeric, criticalOverride)
  const panelHasAbnormal = panelRows.some((r) => r.key.trim() !== '' && r.flag !== 'NORMAL')
  const genderBounds = getDiagnosticGenderBounds(order)
  const enumOptions = getDiagnosticEnumOptions(order.refTextNormal)
  const age = calculateAgeYears(order.dateOfBirth)

  const handleReload = async () => {
    setIsReloading(true)
    setSubmitError(null)
    setConflictDetected(false)
    try {
      await onReloadLatest()
      toast.info('Đã tải lại dữ liệu phiếu CLS mới nhất.')
    } finally {
      setIsReloading(false)
    }
  }

  const handleSubmit = async () => {
    setSubmitError(null)
    setConflictDetected(false)

    if (needsAdminPractitionerPick && !practitionerId) {
      setSubmitError('Tài khoản ADMIN không gắn GPHN — vui lòng chọn nhân sự y tế thực hiện.')
      return
    }

    let payloadNumeric: number | null = null
    let payloadText: string | null = null
    let payloadDetailsJson: string | null = null
    let payloadFlag: string | null = null

    switch (order.resultDataType) {
      case 'NUMERIC': {
        if (validNumeric === null) {
          setSubmitError('Dịch vụ định lượng (NUMERIC) bắt buộc nhập giá trị số hợp lệ.')
          return
        }
        payloadNumeric = validNumeric
        payloadText = null
        payloadDetailsJson = null
        payloadFlag = criticalOverride ? 'CRITICAL' : numericLiveFlag
        break
      }

      case 'TEXT': {
        if (textValue.trim().length === 0) {
          setSubmitError('Vui lòng nhập mô tả kết quả / kết luận CĐHA.')
          return
        }
        payloadNumeric = null
        payloadText = textValue.trim()
        payloadDetailsJson = null
        payloadFlag = manualFlag
        break
      }

      case 'ENUM': {
        if (enumValue.trim().length === 0) {
          setSubmitError('Vui lòng chọn giá trị kết quả (ENUM).')
          return
        }
        payloadNumeric = null
        payloadText = enumValue.trim()
        payloadDetailsJson = null
        payloadFlag = manualFlag
        break
      }

      case 'PANEL_JSON': {
        const nonEmptyRows = panelRows.filter((r) => r.key.trim() !== '' && r.value.trim() !== '')
        if (nonEmptyRows.length === 0) {
          setSubmitError('Vui lòng nhập ít nhất 1 chỉ số con có cả mã chỉ số và giá trị.')
          return
        }
        payloadNumeric = null
        payloadText = textValue.trim() === '' ? null : textValue.trim()
        payloadDetailsJson = serializeRowsToPanelJson(nonEmptyRows)
        payloadFlag = criticalOverride
          ? 'CRITICAL'
          : panelHasAbnormal
            ? 'ABNORMAL'
            : 'NORMAL'
        break
      }
    }

    try {
      const updated = await enterResultMutation.mutateAsync({
        orderId: order.orderId,
        payload: {
          resultNumeric: payloadNumeric,
          resultText: payloadText,
          resultDetailsJson: payloadDetailsJson,
          abnormalFlag: payloadFlag,
          attachmentUrl: attachmentUrl.trim() === '' ? null : attachmentUrl.trim(),
          rowVersion: order.rowVersion,
          practitionerId: needsAdminPractitionerPick ? practitionerId : null,
          reason: reason.trim() === '' ? null : reason.trim(),
        },
      })
      toast.success(`Đã lưu kết quả CLS "${updated.serviceNameSnapshot}" (v${updated.rowVersion}).`)
      onClose()
    } catch (err: unknown) {
      if (isConcurrencyConflictError(err)) {
        setConflictDetected(true)
      }
      setSubmitError(extractApiErrorMessage(err, 'Không thể lưu kết quả cận lâm sàng.'))
    }
  }

  return (
    <>
      <Modal
        isOpen
        variant="drawer"
        size="xl"
        onClose={onClose}
        title={order.serviceNameSnapshot}
        description={`${order.serviceCode} · ${DIAGNOSTIC_CATEGORY_LABELS[order.category]} · Kiểu ${order.resultDataType}`}
        preventClose={enterResultMutation.isPending}
        footer={
          <div className="flex w-full flex-wrap items-center justify-between gap-2">
            <div>
              {canCancel && (
                <Button
                  variant="outline"
                  size="sm"
                  leftIcon={<Ban className="h-3.5 w-3.5 text-red-600" />}
                  onClick={() => setShowCancelModal(true)}
                  disabled={enterResultMutation.isPending}
                >
                  Hủy phiếu CLS
                </Button>
              )}
            </div>
            <div className="flex items-center gap-2">
              <Button variant="outline" onClick={onClose} disabled={enterResultMutation.isPending}>
                Đóng
              </Button>
              {canEdit && (
                <Button
                  variant="primary"
                  isLoading={enterResultMutation.isPending}
                  leftIcon={<CheckCircle2 className="h-4 w-4" />}
                  onClick={handleSubmit}
                >
                  {order.status === 'RESULTED' ? 'Cập nhật kết quả CLS' : 'Lưu & Trả kết quả'}
                </Button>
              )}
            </div>
          </div>
        }
      >
        <div className="space-y-4">
          {/* Patient & Order Metadata Strip */}
          <div className="grid grid-cols-1 divide-y divide-[#E2E8F0] rounded-md border border-[#E2E8F0] bg-[#FAFBFC] text-xs sm:grid-cols-2 sm:divide-x sm:divide-y-0">
            <div className="space-y-1 px-3.5 py-2.5">
              <div className="flex flex-wrap items-center gap-1.5">
                <span className="font-mono font-semibold text-slate-900">{order.caseCode}</span>
                <Badge variant={getExamCaseStatusBadgeVariant(order.caseStatus)} withDot>
                  {EXAM_CASE_STATUS_LABELS[order.caseStatus]}
                </Badge>
              </div>
              <p className="font-semibold text-slate-900">{order.patientFullName}</p>
              <p className="font-mono text-[11px] text-slate-500 tabular-nums">
                {PATIENT_GENDER_LABELS[order.gender]}
                {age !== null ? ` · ${age}t` : ''} · {order.citizenId}
              </p>
            </div>
            <div className="space-y-1 px-3.5 py-2.5">
              <div className="flex flex-wrap items-center gap-1.5">
                <Badge variant={getDiagnosticOrderStatusBadgeVariant(order.status)} withDot>
                  {DIAGNOSTIC_ORDER_STATUS_LABELS[order.status]}
                </Badge>
                <span className="font-mono text-[11px] text-slate-500">v{order.rowVersion}</span>
              </div>
              <p className="text-slate-700">
                {STATION_ORDER_SOURCE_LABELS[order.orderSource]} ·{' '}
                <span className="font-mono tabular-nums">
                  {formatCurrencyVnd(order.priceSnapshot)}
                </span>
              </p>
              <p className="font-mono text-[11px] text-slate-500 tabular-nums">
                {order.resultedAt
                  ? `Trả KQ: ${formatDateTime(order.resultedAt)} (${order.resultedByName ?? '—'})`
                  : `Chỉ định: ${formatDateTime(order.orderedAt)}`}
              </p>
            </div>
          </div>

          {/* Reference Range Snapshot */}
          <div className="rounded-md border border-[#E2E8F0] bg-white px-3.5 py-2.5 text-xs">
            <p className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
              Ngưỡng tham chiếu đã chụp theo giới tính ({PATIENT_GENDER_LABELS[order.gender]})
            </p>
            <div className="mt-1 flex flex-wrap items-baseline gap-2">
              <span className="font-mono text-[13px] font-semibold text-slate-900 tabular-nums">
                {order.refRangeSnapshot ?? order.refTextNormal ?? 'Chưa cấu hình khoảng tham chiếu'}
              </span>
              {order.unitSnapshot && (
                <span className="font-mono text-xs text-slate-500">({order.unitSnapshot})</span>
              )}
              {order.resultDataType === 'NUMERIC' &&
                (genderBounds.min !== null || genderBounds.max !== null) && (
                  <span className="font-mono text-[11px] text-slate-400 tabular-nums">
                    Biên tự động: {genderBounds.min ?? '−∞'} .. {genderBounds.max ?? '+∞'}
                  </span>
                )}
            </div>
          </div>

          {/* 409 Conflict Banner */}
          {conflictDetected && (
            <Alert
              variant="warning"
              title="Xung đột dữ liệu đồng thời (409 Conflict)"
              action={
                <Button
                  variant="outline"
                  size="xs"
                  isLoading={isReloading}
                  leftIcon={<RefreshCw className="h-3.5 w-3.5" />}
                  onClick={handleReload}
                >
                  Tải lại dữ liệu mới nhất
                </Button>
              }
            >
              Kết quả phiếu CLS đã được người dùng khác cập nhật trước đó (
              <span className="font-mono">rowVersion</span> không khớp). Vui lòng tải lại dữ liệu
              mới nhất.
            </Alert>
          )}

          {submitError && !conflictDetected && (
            <Alert variant="error" title="Không thể lưu kết quả CLS">
              {submitError}
            </Alert>
          )}

          {!canEditRole && (
            <Alert variant="info" title="Chế độ chỉ đọc">
              Chỉ vai trò <span className="font-mono">LAB_TECH</span>,{' '}
              <span className="font-mono">DIAGNOSTIC_DOCTOR</span> hoặc{' '}
              <span className="font-mono">ADMIN</span> mới được nhập / chỉnh sửa kết quả CLS.
            </Alert>
          )}

          {/* Result Input by resultDataType */}
          {order.resultDataType === 'NUMERIC' && (
            <div className="space-y-3 rounded-md border border-[#E2E8F0] bg-[#FAFBFC] p-3.5">
              <div className="flex flex-wrap items-end gap-3">
                <div className="w-full max-w-[260px]">
                  <Input
                    id="diag-numeric-value"
                    type="number"
                    step="any"
                    disabled={!canEdit}
                    value={numericText}
                    onChange={(e) => setNumericText(e.target.value)}
                    label="Kết quả định lượng"
                    required
                    placeholder="Nhập giá trị số..."
                    className="font-mono tabular-nums"
                    rightElement={
                      order.unitSnapshot && (
                        <span className="font-mono text-xs">{order.unitSnapshot}</span>
                      )
                    }
                  />
                </div>
                {validNumeric !== null && (
                  <div className="pb-1">
                    <Badge variant={getAbnormalFlagBadgeVariant(numericLiveFlag)} withDot>
                      {CLINICAL_ABNORMAL_FLAG_LABELS[numericLiveFlag]}
                    </Badge>
                  </div>
                )}
              </div>

              {canEdit && (
                <label className="flex items-center gap-2 text-xs text-slate-700">
                  <input
                    type="checkbox"
                    checked={criticalOverride}
                    onChange={(e) => setCriticalOverride(e.target.checked)}
                    className="h-4 w-4 rounded border-slate-300 text-red-600 focus:ring-red-600"
                  />
                  <span>Đánh dấu giá trị nguy kịch (CRITICAL) cần báo bác sĩ ngay</span>
                </label>
              )}
            </div>
          )}

          {order.resultDataType === 'TEXT' && (
            <div className="space-y-3 rounded-md border border-[#E2E8F0] bg-[#FAFBFC] p-3.5">
              <div className="flex items-center justify-between gap-2">
                <label
                  htmlFor="diag-text-value"
                  className="block text-xs font-semibold text-slate-700"
                >
                  Mô tả kết quả / Nhận định CĐHA <span className="text-red-600">*</span>
                </label>
                {canEdit && order.refTextNormal && (
                  <Button
                    variant="outline"
                    size="xs"
                    leftIcon={<Sparkles className="h-3 w-3 text-[#0F766E]" />}
                    onClick={() => {
                      setTextValue(order.refTextNormal ?? '')
                      setManualFlag('NORMAL')
                    }}
                  >
                    Điền nhận định bình thường
                  </Button>
                )}
              </div>
              <textarea
                id="diag-text-value"
                rows={4}
                disabled={!canEdit}
                value={textValue}
                onChange={(e) => setTextValue(e.target.value)}
                placeholder="Nhập kết quả mô tả, nhận định hình ảnh hoặc điện tâm đồ..."
                className="w-full rounded-md border border-[#E2E8F0] bg-white px-3 py-2 text-[13px] text-slate-900 placeholder:text-slate-400 focus:border-[#0F766E] focus:ring-2 focus:ring-[#0F766E]/15 focus:outline-none disabled:bg-slate-100"
              />
              <div className="max-w-xs">
                <Select
                  label="Cờ đánh giá lâm sàng"
                  disabled={!canEdit}
                  value={manualFlag}
                  onChange={(e) => setManualFlag(e.target.value as ClinicalAbnormalFlag)}
                  options={CLINICAL_ABNORMAL_FLAGS.map((f) => ({
                    value: f,
                    label: CLINICAL_ABNORMAL_FLAG_LABELS[f],
                  }))}
                />
              </div>
            </div>
          )}

          {order.resultDataType === 'ENUM' && (
            <div className="space-y-3 rounded-md border border-[#E2E8F0] bg-[#FAFBFC] p-3.5">
              <Select
                id="diag-enum-value"
                label="Kết quả chọn danh mục (ENUM)"
                required
                disabled={!canEdit}
                value={enumValue}
                onChange={(e) => setEnumValue(e.target.value)}
                options={[
                  { value: '', label: '— Chọn kết quả —' },
                  ...enumOptions.map((opt) => ({ value: opt, label: opt })),
                ]}
              />
              <div className="max-w-xs">
                <Select
                  label="Cờ đánh giá lâm sàng"
                  disabled={!canEdit}
                  value={manualFlag}
                  onChange={(e) => setManualFlag(e.target.value as ClinicalAbnormalFlag)}
                  options={CLINICAL_ABNORMAL_FLAGS.map((f) => ({
                    value: f,
                    label: CLINICAL_ABNORMAL_FLAG_LABELS[f],
                  }))}
                />
              </div>
            </div>
          )}

          {order.resultDataType === 'PANEL_JSON' && (
            <div className="space-y-3">
              <div className="flex items-center justify-between gap-2">
                <p className="text-xs font-semibold text-slate-700">
                  Chi tiết bảng thông số đa chỉ số (PANEL_JSON)
                </p>
                <Badge
                  variant={panelHasAbnormal || criticalOverride ? 'danger' : 'active'}
                  withDot
                >
                  {criticalOverride
                    ? 'Nguy kịch (CRITICAL)'
                    : panelHasAbnormal
                      ? 'Có chỉ số bất thường (ABNORMAL)'
                      : 'Tất cả bình thường'}
                </Badge>
              </div>
              <PanelJsonStructuredEditor
                rows={panelRows}
                onChange={setPanelRows}
                serviceCode={order.serviceCode}
                patientGender={order.gender}
                disabled={!canEdit}
              />
              <div className="space-y-1">
                <label
                  htmlFor="diag-panel-summary"
                  className="block text-xs font-semibold text-slate-700"
                >
                  Nhận định tổng hợp bảng xét nghiệm (tùy chọn)
                </label>
                <textarea
                  id="diag-panel-summary"
                  rows={2}
                  disabled={!canEdit}
                  value={textValue}
                  onChange={(e) => setTextValue(e.target.value)}
                  placeholder={order.refTextNormal ?? 'VD: Các chỉ số trong giới hạn bình thường'}
                  className="w-full rounded-md border border-[#E2E8F0] bg-white px-3 py-2 text-[13px] text-slate-900 placeholder:text-slate-400 focus:border-[#0F766E] focus:ring-2 focus:ring-[#0F766E]/15 focus:outline-none disabled:bg-slate-100"
                />
              </div>
            </div>
          )}

          {/* Attachment URL + Admin Practitioner + Reason */}
          {canEdit && (
            <div className="space-y-3">
              <Input
                id="diag-attachment"
                label="Đường dẫn tệp/ảnh đính kèm (tùy chọn)"
                placeholder="https://... hoặc /uploads/xray-..."
                value={attachmentUrl}
                onChange={(e) => setAttachmentUrl(e.target.value)}
              />

              {needsAdminPractitionerPick ? (
                <Select
                  id="diag-practitioner"
                  label="Nhân sự y tế thực hiện (Bắt buộc cho tài khoản ADMIN)"
                  required
                  value={practitionerId}
                  onChange={(e) => setPractitionerId(e.target.value)}
                  options={[
                    { value: '', label: '— Chọn KTV / BS CLS có GPHN hợp lệ —' },
                    ...(practitionersQuery.data ?? []).map((p) => ({
                      value: p.id,
                      label: `${p.practitionerCode} — ${p.fullName} (${p.professionalTitle})`,
                    })),
                  ]}
                />
              ) : (
                practitioner && (
                  <p className="rounded-md border border-[#E2E8F0] bg-[#FAFBFC] px-3 py-2 text-xs text-slate-600">
                    Người trả kết quả:{' '}
                    <span className="font-semibold text-slate-900">{practitioner.fullName}</span>{' '}
                    <span className="font-mono text-slate-500">
                      ({practitioner.practitionerCode} · {practitioner.licenseNumber})
                    </span>
                  </p>
                )
              )}

              <Input
                id="diag-reason"
                label="Ghi chú / Lý do cập nhật (tùy chọn)"
                placeholder="VD: Chạy lại mẫu kiểm chứng kết quả..."
                value={reason}
                onChange={(e) => setReason(e.target.value)}
              />
            </div>
          )}
        </div>
      </Modal>

      <CancelDiagnosticOrderModal
        isOpen={showCancelModal}
        onClose={() => setShowCancelModal(false)}
        orderId={order.orderId}
        caseCode={order.caseCode}
        serviceName={order.serviceNameSnapshot}
        rowVersion={order.rowVersion}
        onCancelled={() => {
          onClose()
        }}
        onConflictReload={onReloadLatest}
      />
    </>
  )
}
