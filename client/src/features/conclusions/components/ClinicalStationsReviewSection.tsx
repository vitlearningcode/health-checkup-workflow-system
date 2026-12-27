import { AbnormalFlagBadge, ClinicalMetricValue } from '../../../shared/components/clinical'
import {
  Badge,
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from '../../../shared/components/ui'
import {
  HEALTH_CLASSIFICATION_LABELS,
  getHealthClassificationBadgeVariant,
  getStationStatusBadgeVariant,
  getStationStatusLabel,
  type HealthClassification,
} from '../../../shared/constants/domain'
import { cn } from '../../../shared/utils/cn'
import { formatDateTime } from '../../../shared/utils/format'
import type { ClinicalParameterObservationDto } from '../../clinical/types'
import { resolveClinicalEnumDisplayValue } from '../schemas'
import type { ConclusionReviewStationDto } from '../types'

function formatParameterValue(param: ClinicalParameterObservationDto): {
  value: string | number | null
  unit: string | null
} {
  if (param.valueNumeric !== null && param.valueNumeric !== undefined) {
    return { value: param.valueNumeric, unit: param.unit }
  }
  if (param.valueCode) {
    return {
      value: resolveClinicalEnumDisplayValue(param.valueCode, param.enumOptionsJson),
      unit: null,
    }
  }
  if (param.valueBool !== null && param.valueBool !== undefined) {
    return { value: param.valueBool ? 'Có' : 'Không', unit: null }
  }
  if (param.valueText && param.valueText.trim() !== '') {
    return { value: param.valueText.trim(), unit: null }
  }
  return { value: null, unit: null }
}

function StationReviewRow({ station }: { station: ConclusionReviewStationDto }) {
  const measuredParams = station.parameters.filter(
    (p) =>
      p.observationId !== null &&
      (p.valueNumeric !== null ||
        p.valueText !== null ||
        p.valueBool !== null ||
        p.valueCode !== null),
  )

  return (
    <div
      className={cn(
        'space-y-2 px-4 py-3',
        station.hasAbnormalFinding && 'bg-[#FFFBFB]',
      )}
    >
      <div className="flex flex-wrap items-start justify-between gap-2">
        <div className="min-w-0 flex-1">
          <div className="flex flex-wrap items-center gap-2">
            <h4 className="text-[13.5px] font-semibold text-slate-900">
              {station.specialtyName}
            </h4>
            {station.orderSource === 'DOCTOR_SUPPLEMENTAL' && (
              <span className="rounded-sm border border-slate-300 bg-white px-1.5 py-0.5 text-[10.5px] font-medium text-slate-600">
                Chỉ định bổ sung
              </span>
            )}
            {station.status !== 'COMPLETED' && (
              <Badge variant={getStationStatusBadgeVariant(station.status)} withDot>
                {getStationStatusLabel(station.status)}
              </Badge>
            )}
          </div>
          <p className="mt-0.5 text-[11.5px] text-slate-500">
            {station.practitionerName ? (
              <>
                Bác sĩ: <span className="font-medium text-slate-700">{station.practitionerName}</span>
                {station.practitionerLicenseNumber && (
                  <span className="ml-1 font-mono text-[11px] text-slate-400">
                    ({station.practitionerLicenseNumber})
                  </span>
                )}
              </>
            ) : (
              'Chưa phân công bác sĩ'
            )}
            {station.completedAt && (
              <span className="ml-2 font-mono text-[11px] text-slate-400 tabular-nums">
                · {formatDateTime(station.completedAt)}
              </span>
            )}
          </p>
        </div>

        <div className="shrink-0">
          {station.status === 'EXEMPTED' ? (
            <span className="text-xs text-slate-500">Miễn khám</span>
          ) : station.specialtyClassification &&
            station.specialtyClassification >= 1 &&
            station.specialtyClassification <= 5 ? (
            <Badge variant={getHealthClassificationBadgeVariant(station.specialtyClassification)}>
              {HEALTH_CLASSIFICATION_LABELS[station.specialtyClassification as HealthClassification]}
            </Badge>
          ) : (
            <span className="text-xs text-slate-400">—</span>
          )}
        </div>
      </div>

      {station.status === 'EXEMPTED' ? (
        <p className="rounded-sm border border-[#E2E8F0] bg-[#FAFBFC] px-2.5 py-1.5 text-xs text-slate-600">
          Lý do miễn khám: {station.exemptionReason || 'Không ghi nhận'}
        </p>
      ) : (
        <>
          {station.specialtyConclusion && (
            <p className="text-[13px] leading-relaxed text-slate-800">
              {station.specialtyConclusion}
            </p>
          )}

          {measuredParams.length > 0 && (
            <div className="grid grid-cols-1 gap-1.5 pt-0.5 sm:grid-cols-2">
              {measuredParams.map((param) => {
                const { value, unit } = formatParameterValue(param)
                const isAbnormal =
                  Boolean(param.abnormalFlag) && param.abnormalFlag !== 'NORMAL'
                const isLongText =
                  param.dataType === 'TEXT' ||
                  (typeof value === 'string' && value.length > 26)
                return (
                  <div
                    key={param.parameterDefId}
                    className={cn(
                      'rounded-sm border px-2.5 py-1.5 text-xs',
                      isLongText
                        ? 'flex flex-col gap-0.5 sm:col-span-2'
                        : 'flex items-center justify-between gap-2',
                      isAbnormal
                        ? 'border-[#FECDD3] bg-[#FFF1F2]/60'
                        : 'border-slate-100 bg-[#FAFBFC]',
                    )}
                  >
                    <span className={cn('text-slate-600', isLongText ? 'text-[11px] font-medium text-slate-500' : 'min-w-0 flex-1')}>
                      {param.paramName}
                    </span>
                    <div className={cn('flex items-center gap-1.5', isLongText ? 'justify-between' : 'shrink-0')}>
                      <ClinicalMetricValue
                        value={value}
                        unit={unit}
                        valueClassName={cn(
                          'text-xs',
                          isLongText && 'font-sans font-medium whitespace-normal break-words',
                          isAbnormal ? 'text-[#BE123C]' : 'text-slate-900',
                        )}
                      />
                      <AbnormalFlagBadge flag={param.abnormalFlag} />
                    </div>
                  </div>
                )
              })}
            </div>
          )}
        </>
      )}
    </div>
  )
}

export function ClinicalStationsReviewSection({
  stations,
}: {
  stations: readonly ConclusionReviewStationDto[]
}) {
  const internalMedicineStations = stations.filter(
    (s) => s.specialtyCode.startsWith('NOI_') || s.parentSpecialtyId !== null,
  )
  const standaloneStations = stations.filter(
    (s) => !s.specialtyCode.startsWith('NOI_') && s.parentSpecialtyId === null,
  )

  return (
    <Card>
      <CardHeader>
        <div>
          <CardTitle>Kết quả Khám chuyên khoa ({stations.length})</CardTitle>
          <CardDescription>
            Tách rõ nhóm Nội khoa và các chuyên khoa độc lập kèm chỉ số đo và đánh giá của bác sĩ
          </CardDescription>
        </div>
      </CardHeader>

      {stations.length === 0 ? (
        <CardContent className="py-4 text-[13px] text-slate-500">
          Hồ sơ này không có hạng mục khám chuyên khoa.
        </CardContent>
      ) : (
        <div className="divide-y divide-[#E2E8F0]">
          {internalMedicineStations.length > 0 && (
            <div>
              <div className="border-b border-[#E2E8F0] bg-[#F8FAFC] px-4 py-1.5 text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
                Nội khoa ({internalMedicineStations.length} chuyên khoa)
              </div>
              <div className="divide-y divide-slate-100">
                {internalMedicineStations.map((st) => (
                  <StationReviewRow key={st.id} station={st} />
                ))}
              </div>
            </div>
          )}

          {standaloneStations.length > 0 && (
            <div>
              <div className="border-b border-[#E2E8F0] bg-[#F8FAFC] px-4 py-1.5 text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
                Chuyên khoa độc lập ({standaloneStations.length})
              </div>
              <div className="divide-y divide-slate-100">
                {standaloneStations.map((st) => (
                  <StationReviewRow key={st.id} station={st} />
                ))}
              </div>
            </div>
          )}
        </div>
      )}
    </Card>
  )
}
