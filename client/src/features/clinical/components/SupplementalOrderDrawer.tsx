import { PlusCircle, Search } from 'lucide-react'
import { useMemo, useState } from 'react'
import { extractApiErrorMessage } from '../../../shared/api/problemDetails'
import {
  Alert,
  Button,
  Input,
  Modal,
  Select,
  useToast,
} from '../../../shared/components/ui'
import {
  DIAGNOSTIC_CATEGORIES,
  DIAGNOSTIC_CATEGORY_LABELS,
  type PatientGender,
} from '../../../shared/constants/domain'
import { cn } from '../../../shared/utils/cn'
import { formatCurrencyVnd } from '../../../shared/utils/format'
import { useDiagnosticServicesQuery } from '../../diagnostics/hooks'
import { useSpecialtiesQuery } from '../../iam/hooks'
import {
  useAddSupplementalDiagnosticFromClinicalMutation,
  useAddSupplementalStationMutation,
} from '../hooks'

export interface SupplementalOrderDrawerProps {
  isOpen: boolean
  onClose: () => void
  examCaseId: string
  caseCode: string
  patientGender: PatientGender
  orderedFromStationId?: string | null
  existingStationSpecialtyIds: readonly string[]
  existingPendingDiagnosticServiceIds: readonly string[]
  onOrdered?: () => void
}

type OrderTab = 'SPECIALTY' | 'DIAGNOSTIC'

export function SupplementalOrderDrawer({
  isOpen,
  onClose,
  examCaseId,
  caseCode,
  patientGender,
  orderedFromStationId,
  existingStationSpecialtyIds,
  existingPendingDiagnosticServiceIds,
  onOrdered,
}: SupplementalOrderDrawerProps) {
  const toast = useToast()
  const [tab, setTab] = useState<OrderTab>('DIAGNOSTIC')
  const [selectedId, setSelectedId] = useState('')
  const [categoryFilter, setCategoryFilter] = useState('')
  const [searchTerm, setSearchTerm] = useState('')
  const [isRequired, setIsRequired] = useState(true)
  const [reason, setReason] = useState('')
  const [submitError, setSubmitError] = useState<string | null>(null)

  const specialtiesQuery = useSpecialtiesQuery(
    { onlyLeaf: true, activeOnly: true },
  )
  const diagnosticServicesQuery = useDiagnosticServicesQuery({ activeOnly: true })

  const addStationMutation = useAddSupplementalStationMutation()
  const addDiagMutation = useAddSupplementalDiagnosticFromClinicalMutation()

  const isSubmitting = addStationMutation.isPending || addDiagMutation.isPending

  const existingSpecSet = useMemo(
    () => new Set(existingStationSpecialtyIds),
    [existingStationSpecialtyIds],
  )
  const existingDiagSet = useMemo(
    () => new Set(existingPendingDiagnosticServiceIds),
    [existingPendingDiagnosticServiceIds],
  )

  const filteredSpecialties = useMemo(() => {
    const q = searchTerm.trim().toLowerCase()
    return (specialtiesQuery.data ?? []).filter((s) => {
      if (!q) return true
      return s.code.toLowerCase().includes(q) || s.name.toLowerCase().includes(q)
    })
  }, [specialtiesQuery.data, searchTerm])

  const filteredDiagnostics = useMemo(() => {
    const q = searchTerm.trim().toLowerCase()
    return (diagnosticServicesQuery.data ?? []).filter((d) => {
      if (categoryFilter && d.category !== categoryFilter) {
        return false
      }
      if (!q) return true
      return d.serviceCode.toLowerCase().includes(q) || d.serviceName.toLowerCase().includes(q)
    })
  }, [diagnosticServicesQuery.data, categoryFilter, searchTerm])

  const selectedSpecialty = (specialtiesQuery.data ?? []).find((s) => s.id === selectedId)
  const selectedDiagnostic = (diagnosticServicesQuery.data ?? []).find((d) => d.id === selectedId)

  const handleClose = () => {
    setSelectedId('')
    setReason('')
    setSubmitError(null)
    onClose()
  }

  const handleSubmit = async () => {
    setSubmitError(null)
    if (!selectedId) {
      setSubmitError('Vui lòng chọn chuyên khoa hoặc dịch vụ CLS cần chỉ định bổ sung.')
      return
    }

    try {
      if (tab === 'SPECIALTY') {
        const created = await addStationMutation.mutateAsync({
          caseId: examCaseId,
          payload: {
            specialtyId: selectedId,
            isRequired,
            reason: reason.trim() === '' ? null : reason.trim(),
          },
        })
        toast.success(
          `Đã chỉ định bổ sung chuyên khoa "${created.specialtyName}" (${formatCurrencyVnd(created.priceSnapshot)}).`,
        )
      } else {
        const created = await addDiagMutation.mutateAsync({
          examCaseId,
          diagnosticServiceId: selectedId,
          orderedFromStationId: orderedFromStationId ?? null,
          isRequired,
          reason: reason.trim() === '' ? null : reason.trim(),
        })
        toast.success(
          `Đã chỉ định bổ sung CLS "${created.serviceNameSnapshot}" (${formatCurrencyVnd(created.priceSnapshot)}).`,
        )
      }
      setSelectedId('')
      setReason('')
      onOrdered?.()
    } catch (err: unknown) {
      setSubmitError(extractApiErrorMessage(err, 'Không thể tạo chỉ định bổ sung.'))
    }
  }

  return (
    <Modal
      isOpen={isOpen}
      variant="drawer"
      size="lg"
      onClose={handleClose}
      title="Chỉ định bổ sung ngoài gói"
      description={`Hồ sơ ${caseCode} · Nguồn chỉ định: DOCTOR_SUPPLEMENTAL`}
      preventClose={isSubmitting}
      footer={
        <>
          <Button variant="outline" onClick={handleClose} disabled={isSubmitting}>
            Đóng
          </Button>
          <Button
            variant="primary"
            isLoading={isSubmitting}
            disabled={!selectedId}
            leftIcon={<PlusCircle className="h-4 w-4" />}
            onClick={handleSubmit}
          >
            Tạo chỉ định bổ sung
          </Button>
        </>
      }
    >
      <div className="space-y-4">
        <Alert variant="info">
          Chỉ định được ghi nhận chi phí phát sinh (<span className="font-mono">DOCTOR_SUPPLEMENTAL</span>
          ), <strong>không chặn luồng khám</strong>. Đơn giá lẻ tại thời điểm chỉ định sẽ được chụp
          cứng (<span className="font-mono">priceSnapshot</span>).
        </Alert>

        {submitError && (
          <Alert variant="error" title="Không thể tạo chỉ định bổ sung">
            {submitError}
          </Alert>
        )}

        {/* Type Tabs */}
        <div className="grid grid-cols-2 gap-2 rounded-md border border-[#E2E8F0] bg-[#FAFBFC] p-1">
          {(
            [
              { key: 'DIAGNOSTIC', label: 'Dịch vụ CLS ngoài gói' },
              { key: 'SPECIALTY', label: 'Chuyên khoa lá ngoài gói' },
            ] as const
          ).map((item) => (
            <button
              key={item.key}
              type="button"
              onClick={() => {
                setTab(item.key)
                setSelectedId('')
                setSubmitError(null)
              }}
              className={cn(
                'rounded-sm px-3 py-1.5 text-xs font-medium transition-colors',
                tab === item.key
                  ? 'border border-[#E2E8F0] bg-white font-semibold text-[#0F766E]'
                  : 'border border-transparent text-slate-600 hover:text-slate-900',
              )}
            >
              {item.label}
            </button>
          ))}
        </div>

        {/* Filter */}
        <div className="grid grid-cols-1 gap-2.5 sm:grid-cols-2">
          <Input
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            placeholder={
              tab === 'SPECIALTY' ? 'Tìm mã hoặc tên chuyên khoa...' : 'Tìm mã hoặc tên CLS...'
            }
            leftElement={<Search className="h-3.5 w-3.5" />}
          />
          {tab === 'DIAGNOSTIC' && (
            <Select
              value={categoryFilter}
              onChange={(e) => setCategoryFilter(e.target.value)}
              options={[
                { value: '', label: 'Tất cả nhóm CLS' },
                ...DIAGNOSTIC_CATEGORIES.map((c) => ({
                  value: c,
                  label: DIAGNOSTIC_CATEGORY_LABELS[c],
                })),
              ]}
            />
          )}
        </div>

        {/* Selectable List */}
        <div className="max-h-72 overflow-y-auto rounded-md border border-[#E2E8F0] bg-white divide-y divide-slate-100">
          {tab === 'SPECIALTY' ? (
            filteredSpecialties.length === 0 ? (
              <p className="p-4 text-center text-xs text-slate-500">
                Không có chuyên khoa lá phù hợp.
              </p>
            ) : (
              filteredSpecialties.map((spec) => {
                const alreadyExists = existingSpecSet.has(spec.id)
                const maleSanBlocked = spec.code === 'SAN_PK' && patientGender === 'MALE'
                const disabled = alreadyExists || maleSanBlocked
                const isSelected = selectedId === spec.id
                return (
                  <button
                    key={spec.id}
                    type="button"
                    disabled={disabled}
                    onClick={() => setSelectedId(spec.id)}
                    className={cn(
                      'flex w-full items-center justify-between gap-3 px-3.5 py-2.5 text-left transition-colors',
                      disabled
                        ? 'cursor-not-allowed bg-slate-50 opacity-55'
                        : isSelected
                          ? 'bg-[#F0FDFA]'
                          : 'hover:bg-slate-50',
                    )}
                  >
                    <div className="min-w-0">
                      <p className="font-mono text-[11.5px] font-medium text-slate-900">
                        {spec.code}
                      </p>
                      <p className="truncate text-[13px] font-medium text-slate-800">
                        {spec.name}
                      </p>
                      {alreadyExists && (
                        <p className="text-[11px] text-slate-500">Đã có trong hồ sơ</p>
                      )}
                      {maleSanBlocked && (
                        <p className="text-[11px] text-red-600">Không áp dụng cho bệnh nhân Nam</p>
                      )}
                    </div>
                    <span className="shrink-0 font-mono text-xs font-semibold text-slate-900 tabular-nums">
                      {formatCurrencyVnd(spec.defaultPrice)}
                    </span>
                  </button>
                )
              })
            )
          ) : filteredDiagnostics.length === 0 ? (
            <p className="p-4 text-center text-xs text-slate-500">
              Không có dịch vụ CLS phù hợp.
            </p>
          ) : (
            filteredDiagnostics.map((svc) => {
              const hasPending = existingDiagSet.has(svc.id)
              const isSelected = selectedId === svc.id
              return (
                <button
                  key={svc.id}
                  type="button"
                  disabled={hasPending}
                  onClick={() => setSelectedId(svc.id)}
                  className={cn(
                    'flex w-full items-center justify-between gap-3 px-3.5 py-2.5 text-left transition-colors',
                    hasPending
                      ? 'cursor-not-allowed bg-slate-50 opacity-55'
                      : isSelected
                        ? 'bg-[#F0FDFA]'
                        : 'hover:bg-slate-50',
                  )}
                >
                  <div className="min-w-0">
                    <p className="font-mono text-[11.5px] font-medium text-slate-900">
                      {svc.serviceCode}{' '}
                      <span className="text-slate-400">· {svc.resultDataType}</span>
                    </p>
                    <p className="truncate text-[13px] font-medium text-slate-800">
                      {svc.serviceName}
                    </p>
                    {hasPending && (
                      <p className="text-[11px] text-amber-700">
                        Đang có phiếu chờ kết quả (ORDERED)
                      </p>
                    )}
                  </div>
                  <div className="shrink-0 text-right">
                    <p className="font-mono text-xs font-semibold text-slate-900 tabular-nums">
                      {formatCurrencyVnd(svc.defaultPrice)}
                    </p>
                    {svc.unit && (
                      <p className="font-mono text-[11px] text-slate-400">{svc.unit}</p>
                    )}
                  </div>
                </button>
              )
            })
          )}
        </div>

        {/* Selected Price Snapshot Preview */}
        {(selectedSpecialty || selectedDiagnostic) && (
          <div className="flex items-center justify-between rounded-md border border-[#0F766E]/30 bg-[#F0FDFA] px-3.5 py-2.5 text-xs">
            <div className="min-w-0">
              <p className="font-semibold text-slate-900">
                {selectedSpecialty?.name ?? selectedDiagnostic?.serviceName}
              </p>
              <p className="font-mono text-[11px] text-slate-600">
                priceSnapshot · DOCTOR_SUPPLEMENTAL
              </p>
            </div>
            <span className="shrink-0 font-mono text-sm font-bold text-[#0F766E] tabular-nums">
              {formatCurrencyVnd(
                selectedSpecialty?.defaultPrice ?? selectedDiagnostic?.defaultPrice ?? 0,
              )}
            </span>
          </div>
        )}

        {/* Required & Reason */}
        <label className="flex items-center gap-2 rounded-md border border-[#E2E8F0] bg-[#FAFBFC] px-3 py-2 text-xs text-slate-700">
          <input
            type="checkbox"
            checked={isRequired}
            onChange={(e) => setIsRequired(e.target.checked)}
            className="h-4 w-4 rounded border-slate-300 text-[#0F766E] focus:ring-[#0F766E]"
          />
          <span>
            Bắt buộc hoàn tất trước khi Kết luận (nếu hồ sơ đang chờ kết luận sẽ tự kéo về đang
            khám)
          </span>
        </label>

        <div className="space-y-1">
          <label htmlFor="supp-reason" className="block text-xs font-semibold text-slate-700">
            Lý do chỉ định lâm sàng (tùy chọn)
          </label>
          <textarea
            id="supp-reason"
            rows={2}
            value={reason}
            onChange={(e) => setReason(e.target.value)}
            placeholder="VD: Huyết áp 145/92 mmHg, cần đo thêm Điện tâm đồ thường quy..."
            className="w-full rounded-md border border-[#E2E8F0] bg-white px-3 py-2 text-[13px] text-slate-900 placeholder:text-slate-400 focus:border-[#0F766E] focus:ring-2 focus:ring-[#0F766E]/15 focus:outline-none"
          />
        </div>
      </div>
    </Modal>
  )
}
