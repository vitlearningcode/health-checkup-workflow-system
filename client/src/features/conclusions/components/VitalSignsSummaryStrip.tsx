import { AbnormalFlagBadge, ClinicalMetricValue } from '../../../shared/components/clinical'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '../../../shared/components/ui'
import {
  HEALTH_CLASSIFICATION_LABELS,
  type HealthClassification,
} from '../../../shared/constants/domain'
import { formatDateTime } from '../../../shared/utils/format'
import type { VitalSignsDto } from '../../vitals/types'
import { getBloodPressureFlag, getPulseFlag, getTemperatureFlag } from '../../vitals/schemas'

function getBmiFlag(bmi: number | null): 'LOW' | 'HIGH' | 'NORMAL' | null {
  if (bmi === null || !Number.isFinite(bmi)) {
    return null
  }
  if (bmi < 18.5) return 'LOW'
  if (bmi >= 25.0) return 'HIGH'
  return 'NORMAL'
}

export function VitalSignsSummaryStrip({
  vitalSigns,
  requiresVitals,
}: {
  vitalSigns: VitalSignsDto | null
  requiresVitals: boolean
}) {
  const bmiFlag = getBmiFlag(vitalSigns?.bmi ?? null)
  const bpFlag = getBloodPressureFlag(
    vitalSigns?.systolicBp ?? null,
    vitalSigns?.diastolicBp ?? null,
  )
  const pulseFlag = getPulseFlag(vitalSigns?.pulseRate ?? null)
  const tempFlag = getTemperatureFlag(vitalSigns?.temperatureC ?? null)

  return (
    <Card>
      <CardHeader>
        <div>
          <CardTitle>Thể lực &amp; Sinh hiệu</CardTitle>
          <CardDescription>
            {vitalSigns
              ? `Ghi nhận bởi ${vitalSigns.recordedByName ?? 'Điều dưỡng'} · ${formatDateTime(vitalSigns.updatedAt)}`
              : requiresVitals
                ? 'Hạng mục bắt buộc — chưa ghi nhận sinh hiệu'
                : 'Không bắt buộc cho hồ sơ này'}
          </CardDescription>
        </div>
        {vitalSigns && tempFlag && tempFlag !== 'NORMAL' && (
          <div className="flex items-center gap-1.5 text-xs">
            <span className="text-slate-500">Nhiệt độ:</span>
            <ClinicalMetricValue
              value={vitalSigns.temperatureC?.toFixed(1)}
              unit="°C"
              valueClassName="text-xs text-[#BE123C]"
            />
            <AbnormalFlagBadge flag={tempFlag} />
          </div>
        )}
      </CardHeader>

      {!vitalSigns ? (
        <CardContent className="py-3.5 text-[13px] text-slate-500">
          Chưa có dữ liệu đo thể lực và sinh hiệu.
        </CardContent>
      ) : (
        <div className="grid grid-cols-2 divide-x divide-y divide-slate-200 sm:grid-cols-3 lg:grid-cols-6 lg:divide-y-0">
          <div className="px-3.5 py-3">
            <p className="text-[11.5px] text-slate-500">Chiều cao</p>
            <div className="mt-1 text-[15px]">
              <ClinicalMetricValue value={vitalSigns.heightCm} unit="cm" valueClassName="text-slate-900" />
            </div>
          </div>

          <div className="px-3.5 py-3">
            <p className="text-[11.5px] text-slate-500">Cân nặng</p>
            <div className="mt-1 text-[15px]">
              <ClinicalMetricValue value={vitalSigns.weightKg} unit="kg" valueClassName="text-slate-900" />
            </div>
          </div>

          <div className="px-3.5 py-3">
            <p className="text-[11.5px] text-slate-500">BMI</p>
            <div className="mt-1 flex flex-wrap items-center gap-1.5 text-[15px]">
              <ClinicalMetricValue
                value={vitalSigns.bmi !== null ? vitalSigns.bmi.toFixed(1) : null}
                unit="kg/m²"
                valueClassName={
                  bmiFlag === 'HIGH'
                    ? 'text-[#BE123C]'
                    : bmiFlag === 'LOW'
                      ? 'text-[#B45309]'
                      : 'text-slate-900'
                }
              />
              {bmiFlag && bmiFlag !== 'NORMAL' && <AbnormalFlagBadge flag={bmiFlag} />}
            </div>
          </div>

          <div className="px-3.5 py-3">
            <p className="text-[11.5px] text-slate-500">Mạch</p>
            <div className="mt-1 flex flex-wrap items-center gap-1.5 text-[15px]">
              <ClinicalMetricValue
                value={vitalSigns.pulseRate}
                unit="lần/phút"
                valueClassName={
                  pulseFlag === 'HIGH'
                    ? 'text-[#BE123C]'
                    : pulseFlag === 'LOW'
                      ? 'text-[#B45309]'
                      : 'text-slate-900'
                }
              />
              {pulseFlag && pulseFlag !== 'NORMAL' && <AbnormalFlagBadge flag={pulseFlag} />}
            </div>
          </div>

          <div className="px-3.5 py-3">
            <p className="text-[11.5px] text-slate-500">Huyết áp</p>
            <div className="mt-1 flex flex-wrap items-center gap-1.5 text-[15px]">
              <ClinicalMetricValue
                value={
                  vitalSigns.systolicBp !== null && vitalSigns.diastolicBp !== null
                    ? `${vitalSigns.systolicBp}/${vitalSigns.diastolicBp}`
                    : null
                }
                unit="mmHg"
                valueClassName={
                  bpFlag === 'HIGH'
                    ? 'text-[#BE123C]'
                    : bpFlag === 'LOW'
                      ? 'text-[#B45309]'
                      : 'text-slate-900'
                }
              />
              {bpFlag && bpFlag !== 'NORMAL' && <AbnormalFlagBadge flag={bpFlag} />}
            </div>
          </div>

          <div className="px-3.5 py-3">
            <p className="text-[11.5px] text-slate-500">Phân loại thể lực</p>
            <p className="mt-1 text-[14px] font-semibold text-slate-900">
              {vitalSigns.physicalClassification &&
              vitalSigns.physicalClassification >= 1 &&
              vitalSigns.physicalClassification <= 5
                ? HEALTH_CLASSIFICATION_LABELS[
                    vitalSigns.physicalClassification as HealthClassification
                  ]
                : '—'}
            </p>
          </div>
        </div>
      )}
    </Card>
  )
}
