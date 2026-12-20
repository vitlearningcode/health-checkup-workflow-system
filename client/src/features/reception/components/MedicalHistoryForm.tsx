import { RotateCcw } from 'lucide-react'
import { useState } from 'react'
import { Button, Input } from '../../../shared/components/ui'
import type { PatientGender } from '../../../shared/constants/domain'
import { cn } from '../../../shared/utils/cn'
import {
  MEDICAL_HISTORY_SCHEMA_VERSION,
  PERSONAL_HISTORY_QUESTIONS,
  countPositiveMedicalHistory,
  createDefaultMedicalHistory,
} from '../medicalHistoryQuestions'
import type { MedicalHistoryPayloadDto, PersonalChecklistKey } from '../types'

export interface MedicalHistoryFormProps {
  value: MedicalHistoryPayloadDto
  onChange: (next: MedicalHistoryPayloadDto) => void
  patientGender: PatientGender
  disabled?: boolean
  compact?: boolean
}

function BinaryChoiceToggle({
  value,
  onChange,
  disabled,
  falseLabel = 'Không',
  trueLabel = 'Có',
  ariaLabel,
}: {
  value: boolean
  onChange: (next: boolean) => void
  disabled?: boolean
  falseLabel?: string
  trueLabel?: string
  ariaLabel: string
}) {
  return (
    <div
      role="group"
      aria-label={ariaLabel}
      className="inline-flex shrink-0 overflow-hidden rounded-md border border-[#E2E8F0] bg-[#FAFBFC]"
    >
      <button
        type="button"
        disabled={disabled}
        aria-pressed={!value}
        onClick={() => onChange(false)}
        className={cn(
          'px-2.5 py-1 text-[12px] font-medium transition-colors focus-visible:z-10 focus-visible:ring-2 focus-visible:ring-[#0F766E]/30 focus-visible:outline-none disabled:cursor-not-allowed disabled:opacity-55',
          !value
            ? 'bg-slate-800 text-white'
            : 'bg-white text-slate-600 hover:bg-slate-50 hover:text-slate-900',
        )}
      >
        {falseLabel}
      </button>
      <button
        type="button"
        disabled={disabled}
        aria-pressed={value}
        onClick={() => onChange(true)}
        className={cn(
          'border-l border-[#E2E8F0] px-2.5 py-1 text-[12px] font-medium transition-colors focus-visible:z-10 focus-visible:ring-2 focus-visible:ring-[#0F766E]/30 focus-visible:outline-none disabled:cursor-not-allowed disabled:opacity-55',
          value
            ? 'bg-amber-600 text-white'
            : 'bg-white text-slate-600 hover:bg-slate-50 hover:text-slate-900',
        )}
      >
        {trueLabel}
      </button>
    </div>
  )
}

export function MedicalHistoryForm({
  value,
  onChange,
  patientGender,
  disabled = false,
  compact = false,
}: MedicalHistoryFormProps) {
  const [obstetricExpanded, setObstetricExpanded] = useState(
    Boolean(value.obstetricHistory && value.obstetricHistory.trim().length > 0),
  )

  const positiveCount = countPositiveMedicalHistory(value)
  const hasPersonalPositive = PERSONAL_HISTORY_QUESTIONS.some(
    (q) => value.personalChecklist[q.key],
  )
  const isMale = patientGender === 'MALE'
  const showObstetricInput =
    !isMale && (obstetricExpanded || Boolean(value.obstetricHistory?.trim()))

  const handleResetAllNo = () => {
    setObstetricExpanded(false)
    onChange(createDefaultMedicalHistory())
  }

  const handleToggleChecklist = (key: PersonalChecklistKey, checked: boolean) => {
    const nextChecklist = {
      ...value.personalChecklist,
      [key]: checked,
    }
    const stillAnyPositive = PERSONAL_HISTORY_QUESTIONS.some((q) => nextChecklist[q.key])
    onChange({
      ...value,
      schemaVersion: value.schemaVersion || MEDICAL_HISTORY_SCHEMA_VERSION,
      personalChecklist: nextChecklist,
      otherDiseaseDetails: stillAnyPositive ? value.otherDiseaseDetails : null,
    })
  }

  return (
    <div className="space-y-4">
      {/* Toolbar */}
      <div className="flex flex-wrap items-center justify-between gap-2 rounded-md border border-[#E2E8F0] bg-[#F8FAFC] px-3.5 py-2">
        <div className="flex flex-wrap items-center gap-2 text-xs">
          <span className="font-semibold text-slate-800">
            Bảng khai tiền sử Mẫu số 03 (22 câu hỏi)
          </span>
          <span className="text-slate-300">·</span>
          <span
            className={cn(
              'font-mono tabular-nums',
              positiveCount > 0 ? 'font-semibold text-amber-700' : 'text-slate-500',
            )}
          >
            {positiveCount > 0 ? `${positiveCount} mục khai "Có"` : 'Mặc định: Tất cả Không'}
          </span>
        </div>

        <Button
          type="button"
          variant="outline"
          size="xs"
          disabled={disabled}
          leftIcon={<RotateCcw className="h-3 w-3" />}
          onClick={handleResetAllNo}
        >
          Đặt lại tất cả Không
        </Button>
      </div>

      {/* Section 1: Tiền sử gia đình */}
      <section className="rounded-md border border-[#E2E8F0] bg-white">
        <div className="flex items-center justify-between gap-3 border-b border-slate-100 bg-[#FAFBFC] px-3.5 py-2">
          <h4 className="text-[12px] font-semibold tracking-wide text-slate-700 uppercase">
            1. Tiền sử gia đình
          </h4>
          <span className="font-mono text-[11px] text-slate-400">familyHistory</span>
        </div>
        <div className="p-3.5">
          <div className="flex items-start justify-between gap-3">
            <p className="text-[13px] leading-snug text-slate-800">
              Trong gia đình có ai mắc bệnh truyền nhiễm, tim mạch, đái tháo đường, lao, hen phế
              quản, ung thư, động kinh, rối loạn tâm thần hoặc bệnh khác?
            </p>
            <BinaryChoiceToggle
              ariaLabel="Tiền sử gia đình có bệnh"
              value={value.familyHistory.hasDisease}
              disabled={disabled}
              onChange={(checked) =>
                onChange({
                  ...value,
                  familyHistory: {
                    hasDisease: checked,
                    details: checked ? value.familyHistory.details : null,
                  },
                })
              }
            />
          </div>

          {value.familyHistory.hasDisease && (
            <div className="mt-2.5">
              <Input
                placeholder="Nhập chi tiết bệnh lý gia đình (VD: Cha bị Đái tháo đường type 2)..."
                value={value.familyHistory.details ?? ''}
                disabled={disabled}
                onChange={(e) =>
                  onChange({
                    ...value,
                    familyHistory: {
                      hasDisease: true,
                      details: e.target.value,
                    },
                  })
                }
              />
            </div>
          )}
        </div>
      </section>

      {/* Section 2: Tiền sử bản thân — 22 câu hỏi */}
      <section className="rounded-md border border-[#E2E8F0] bg-white">
        <div className="flex items-center justify-between gap-3 border-b border-[#E2E8F0] bg-[#FAFBFC] px-3.5 py-2">
          <h4 className="text-[12px] font-semibold tracking-wide text-slate-700 uppercase">
            2. Tiền sử, bệnh sử bản thân (22 câu hỏi)
          </h4>
          <span className="font-mono text-[11px] text-slate-400">TT25_PL24_MAU03_HIST_V1</span>
        </div>

        <div
          className={cn(
            'grid grid-cols-1 divide-y divide-slate-100',
            !compact && 'lg:grid-cols-2 lg:divide-y-0',
          )}
        >
          {PERSONAL_HISTORY_QUESTIONS.map((q, idx) => {
            const isYes = value.personalChecklist[q.key]
            const isQ22 = q.key === 'q22_other_disease'

            return (
              <div
                key={q.key}
                className={cn(
                  'px-3.5 py-2.5 transition-colors',
                  !compact && 'border-b border-slate-100 lg:odd:border-r lg:odd:border-r-slate-100',
                  !compact && idx >= PERSONAL_HISTORY_QUESTIONS.length - 2 && 'lg:border-b-0',
                  isYes ? 'bg-amber-50/45' : 'hover:bg-slate-50/60',
                )}
              >
                <div className="flex items-center justify-between gap-3">
                  <div className="flex min-w-0 items-start gap-2">
                    <span
                      className={cn(
                        'mt-0.5 shrink-0 font-mono text-[11.5px] font-medium tabular-nums',
                        isYes ? 'text-amber-700' : 'text-slate-400',
                      )}
                    >
                      {q.index}
                    </span>
                    <span
                      className={cn(
                        'text-[13px] leading-snug',
                        isYes ? 'font-medium text-slate-900' : 'text-slate-700',
                      )}
                    >
                      {q.label}
                    </span>
                  </div>

                  <BinaryChoiceToggle
                    ariaLabel={`Câu ${q.index}: ${q.label}`}
                    value={isYes}
                    disabled={disabled}
                    onChange={(checked) => handleToggleChecklist(q.key, checked)}
                  />
                </div>

                {isQ22 && isYes && (
                  <div className="mt-2 pl-6">
                    <Input
                      placeholder="Ghi rõ tên bệnh khác và thời gian mắc..."
                      value={value.otherDiseaseDetails ?? ''}
                      disabled={disabled}
                      onChange={(e) =>
                        onChange({
                          ...value,
                          otherDiseaseDetails: e.target.value,
                        })
                      }
                    />
                  </div>
                )}
              </div>
            )
          })}
        </div>

        {hasPersonalPositive && !value.personalChecklist.q22_other_disease && (
          <div className="border-t border-[#E2E8F0] bg-[#FAFBFC] px-3.5 py-2.5">
            <Input
              label="Ghi chú chi tiết các câu hỏi khai 'Có' ở trên (tùy chọn)"
              placeholder="VD: Cận thị nhẹ 2 mắt -1.5D; Tăng huyết áp độ I phát hiện năm 2024..."
              value={value.otherDiseaseDetails ?? ''}
              disabled={disabled}
              onChange={(e) =>
                onChange({
                  ...value,
                  otherDiseaseDetails: e.target.value,
                })
              }
            />
          </div>
        )}
      </section>

      {/* Section 3: Dị ứng / Thuốc đang dùng */}
      <section className="rounded-md border border-[#E2E8F0] bg-white">
        <div className="flex items-center justify-between gap-3 border-b border-slate-100 bg-[#FAFBFC] px-3.5 py-2">
          <h4 className="text-[12px] font-semibold tracking-wide text-slate-700 uppercase">
            3. Dị ứng &amp; Thuốc đang điều trị hiện tại
          </h4>
          <span className="font-mono text-[11px] text-slate-400">currentTreatment</span>
        </div>
        <div className="p-3.5">
          <div className="flex items-start justify-between gap-3">
            <p className="text-[13px] leading-snug text-slate-800">
              Hiện tại có đang điều trị bệnh, sử dụng thuốc định kỳ hoặc có tiền sử dị ứng thuốc /
              thức ăn nào không?
            </p>
            <BinaryChoiceToggle
              ariaLabel="Đang điều trị hoặc dùng thuốc"
              value={value.currentTreatment.isUnderTreatment}
              disabled={disabled}
              onChange={(checked) =>
                onChange({
                  ...value,
                  currentTreatment: {
                    isUnderTreatment: checked,
                    details: checked ? value.currentTreatment.details : null,
                  },
                })
              }
            />
          </div>

          {value.currentTreatment.isUnderTreatment && (
            <div className="mt-2.5">
              <Input
                placeholder="Ghi rõ tên thuốc, liều dùng, tình trạng dị ứng (VD: Amlodipine 5mg/ngày)..."
                value={value.currentTreatment.details ?? ''}
                disabled={disabled}
                onChange={(e) =>
                  onChange({
                    ...value,
                    currentTreatment: {
                      isUnderTreatment: true,
                      details: e.target.value,
                    },
                  })
                }
              />
            </div>
          )}
        </div>
      </section>

      {/* Section 4: Tiền sử Sản phụ khoa */}
      <section
        className={cn(
          'rounded-md border border-[#E2E8F0]',
          isMale ? 'bg-[#F8FAFC] opacity-75' : 'bg-white',
        )}
      >
        <div className="flex items-center justify-between gap-3 border-b border-slate-100 bg-[#FAFBFC] px-3.5 py-2">
          <h4 className="text-[12px] font-semibold tracking-wide text-slate-700 uppercase">
            4. Tiền sử Sản phụ khoa (Thai sản)
          </h4>
          <span className="text-[11px] font-medium text-slate-500">
            {isMale ? 'Tự ẩn · Không áp dụng cho Nam' : 'Áp dụng cho người khám Nữ'}
          </span>
        </div>

        <div className="p-3.5">
          {isMale ? (
            <p className="text-xs text-slate-500">
              Mục tiền sử sản phụ khoa được tự động vô hiệu hóa và để trống khi giới tính người khám
              là <strong>Nam</strong>.
            </p>
          ) : (
            <>
              <div className="flex items-start justify-between gap-3">
                <p className="text-[13px] leading-snug text-slate-800">
                  Tiền sử thai sản, kinh nguyệt, mang thai hiện tại hoặc phẫu thuật sản phụ khoa.
                </p>
                <BinaryChoiceToggle
                  ariaLabel="Tiền sử sản phụ khoa"
                  falseLabel="Không ghi nhận"
                  trueLabel="Có khai báo"
                  value={showObstetricInput}
                  disabled={disabled}
                  onChange={(checked) => {
                    setObstetricExpanded(checked)
                    if (!checked) {
                      onChange({
                        ...value,
                        obstetricHistory: null,
                      })
                    }
                  }}
                />
              </div>

              {showObstetricInput && (
                <div className="mt-2.5">
                  <Input
                    placeholder="VD: Chưa lập gia đình, kinh nguyệt đều / PARA 1001, mổ lấy thai 2022..."
                    value={value.obstetricHistory ?? ''}
                    disabled={disabled}
                    onChange={(e) =>
                      onChange({
                        ...value,
                        obstetricHistory: e.target.value,
                      })
                    }
                  />
                </div>
              )}
            </>
          )}
        </div>
      </section>
    </div>
  )
}
