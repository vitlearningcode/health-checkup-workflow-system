import { MessageSquarePlus } from 'lucide-react'
import { useState } from 'react'
import { Badge, Select } from '../../../shared/components/ui'
import {
  CLINICAL_ABNORMAL_FLAG_LABELS,
  CLINICAL_PARAMETER_DATA_TYPE_LABELS,
  getAbnormalFlagBadgeVariant,
  type PatientGender,
} from '../../../shared/constants/domain'
import { cn } from '../../../shared/utils/cn'
import { parseEnumOptionsJson } from '../../catalog/schemas'
import { evaluateParameterState, formatNormalRangeLabel } from '../schemas'
import type { ClinicalParameterObservationDto, ParameterDraftValue } from '../types'

export interface DynamicParameterFieldProps {
  param: ClinicalParameterObservationDto
  value: ParameterDraftValue
  patientGender: PatientGender
  disabled?: boolean
  onChange: (next: ParameterDraftValue) => void
}

export function DynamicParameterField({
  param,
  value,
  patientGender,
  disabled = false,
  onChange,
}: DynamicParameterFieldProps) {
  const [showNote, setShowNote] = useState(value.note.trim().length > 0)
  const evaluated = evaluateParameterState(param, value, patientGender)
  const normalRangeLabel =
    param.dataType === 'NUMERIC' ? formatNormalRangeLabel(param, patientGender) : null
  const enumOptions =
    param.dataType === 'ENUM' ? parseEnumOptionsJson(param.enumOptionsJson) : []

  const isAbnormal = !evaluated.isEmpty && evaluated.abnormalFlag !== 'NORMAL'

  return (
    <div
      className={cn(
        'rounded-md border bg-white px-3.5 py-2.5 transition-colors',
        evaluated.validationError
          ? 'border-red-300 bg-red-50/20'
          : isAbnormal
            ? 'border-amber-200 bg-amber-50/20'
            : 'border-[#E2E8F0]',
      )}
    >
      {/* Top Meta Line */}
      <div className="mb-1.5 flex flex-wrap items-center justify-between gap-2">
        <div className="flex min-w-0 flex-wrap items-center gap-x-2 gap-y-0.5">
          <label
            htmlFor={`param-${param.parameterDefId}`}
            className="text-[13px] font-semibold text-slate-900"
          >
            {param.paramName}
            {param.isRequired && <span className="ml-0.5 text-red-600">*</span>}
          </label>
          <span className="font-mono text-[11px] text-slate-400">{param.paramCode}</span>
          <span className="text-[11px] text-slate-400">
            {CLINICAL_PARAMETER_DATA_TYPE_LABELS[param.dataType]}
          </span>
          {normalRangeLabel && (
            <span className="font-mono text-[11.5px] text-slate-500 tabular-nums">
              BT: {normalRangeLabel}
            </span>
          )}
        </div>

        <div className="flex items-center gap-2">
          {isAbnormal && (
            <Badge variant={getAbnormalFlagBadgeVariant(evaluated.abnormalFlag)} withDot>
              {CLINICAL_ABNORMAL_FLAG_LABELS[evaluated.abnormalFlag]}
            </Badge>
          )}
          {!disabled && !showNote && (
            <button
              type="button"
              onClick={() => setShowNote(true)}
              className="inline-flex items-center gap-1 text-[11px] font-medium text-slate-400 hover:text-[#0F766E]"
            >
              <MessageSquarePlus className="h-3 w-3" />
              Ghi chú
            </button>
          )}
        </div>
      </div>

      {/* Input Control by dataType */}
      {param.dataType === 'NUMERIC' && (
        <div className="space-y-1">
          <div className="flex flex-wrap items-center gap-2">
            <div className="relative flex w-full max-w-[240px] items-center">
              <input
                id={`param-${param.parameterDefId}`}
                type="number"
                step="any"
                disabled={disabled}
                value={value.numericText}
                onChange={(e) =>
                  onChange({
                    ...value,
                    numericText: e.target.value,
                    abnormalFlag: 'NORMAL',
                  })
                }
                placeholder="Nhập số..."
                className={cn(
                  'h-8.5 w-full rounded-md border bg-white px-3 font-mono text-[13px] text-slate-900 tabular-nums focus:border-[#0F766E] focus:ring-2 focus:ring-[#0F766E]/15 focus:outline-none disabled:bg-slate-100 disabled:text-slate-500',
                  evaluated.validationError
                    ? 'border-red-400 focus:border-red-600 focus:ring-red-600/15'
                    : 'border-[#E2E8F0]',
                  param.unit && 'pr-16',
                )}
              />
              {param.unit && (
                <span className="pointer-events-none absolute inset-y-0 right-0 flex items-center pr-2.5 font-mono text-[11.5px] text-slate-500">
                  {param.unit}
                </span>
              )}
            </div>
            {(param.validMin !== null || param.validMax !== null) && (
              <span className="font-mono text-[11px] text-slate-400 tabular-nums">
                Hợp lệ: {param.validMin ?? '−∞'} .. {param.validMax ?? '+∞'}
              </span>
            )}
          </div>
          {evaluated.validationError && (
            <p className="text-xs font-medium text-red-600">{evaluated.validationError}</p>
          )}
        </div>
      )}

      {param.dataType === 'TEXT' && (
        <div className="space-y-1.5">
          <textarea
            id={`param-${param.parameterDefId}`}
            rows={2}
            disabled={disabled}
            value={value.textValue}
            onChange={(e) => onChange({ ...value, textValue: e.target.value })}
            placeholder="Nhập mô tả nhận định lâm sàng..."
            className="w-full rounded-md border border-[#E2E8F0] bg-white px-3 py-1.5 text-[13px] text-slate-900 placeholder:text-slate-400 focus:border-[#0F766E] focus:ring-2 focus:ring-[#0F766E]/15 focus:outline-none disabled:bg-slate-100 disabled:text-slate-500"
          />
          {!disabled && (
            <div className="flex items-center gap-1.5">
              <span className="text-[11px] text-slate-500">Đánh dấu:</span>
              <div className="inline-flex rounded-sm border border-[#E2E8F0] bg-[#FAFBFC] p-0.5">
                {(
                  [
                    { flag: 'NORMAL', label: 'Bình thường' },
                    { flag: 'ABNORMAL', label: 'Bất thường' },
                  ] as const
                ).map((opt) => {
                  const selected = value.abnormalFlag === opt.flag
                  return (
                    <button
                      key={opt.flag}
                      type="button"
                      onClick={() => onChange({ ...value, abnormalFlag: opt.flag })}
                      className={cn(
                        'rounded-sm px-2 py-0.5 text-[11px] font-medium transition-colors',
                        selected
                          ? opt.flag === 'ABNORMAL'
                            ? 'bg-red-50 font-semibold text-red-700'
                            : 'bg-white font-semibold text-[#0F766E]'
                          : 'text-slate-500 hover:text-slate-800',
                      )}
                    >
                      {opt.label}
                    </button>
                  )
                })}
              </div>
            </div>
          )}
        </div>
      )}

      {param.dataType === 'BOOLEAN' && (
        <div className="flex flex-wrap items-center gap-2">
          <div className="inline-flex rounded-md border border-[#E2E8F0] bg-[#FAFBFC] p-0.5">
            {(
              [
                { val: false, label: 'Không' },
                { val: true, label: 'Có' },
              ] as const
            ).map((opt) => {
              const selected = value.boolValue === opt.val
              return (
                <button
                  key={String(opt.val)}
                  type="button"
                  disabled={disabled}
                  onClick={() =>
                    onChange({
                      ...value,
                      boolValue: opt.val,
                    })
                  }
                  className={cn(
                    'min-w-[76px] rounded-sm px-3 py-1 text-xs font-medium transition-colors disabled:opacity-60',
                    selected
                      ? 'bg-[#F0FDFA] font-semibold text-[#0F766E] border border-[#0F766E]/40'
                      : 'border border-transparent text-slate-600 hover:text-slate-900',
                  )}
                >
                  {opt.label}
                </button>
              )
            })}
          </div>
          {!disabled && value.boolValue !== null && !param.isRequired && (
            <button
              type="button"
              onClick={() => onChange({ ...value, boolValue: null, abnormalFlag: 'NORMAL' })}
              className="text-[11px] text-slate-400 hover:text-slate-700"
            >
              Xóa chọn
            </button>
          )}
        </div>
      )}

      {param.dataType === 'ENUM' && (
        <div>
          {enumOptions.length > 0 && enumOptions.length <= 4 ? (
            <div className="flex flex-wrap gap-1.5">
              {enumOptions.map((opt) => {
                const selected = value.codeValue === opt.code
                return (
                  <button
                    key={opt.code}
                    type="button"
                    disabled={disabled}
                    onClick={() =>
                      onChange({
                        ...value,
                        codeValue: opt.code,
                        abnormalFlag: 'NORMAL',
                      })
                    }
                    className={cn(
                      'rounded-md border px-3 py-1.5 text-xs font-medium transition-colors disabled:opacity-60',
                      selected
                        ? opt.code.toUpperCase() === 'NORMAL'
                          ? 'border-[#0F766E] bg-[#F0FDFA] font-semibold text-[#0F766E]'
                          : 'border-amber-300 bg-amber-50 font-semibold text-amber-800'
                        : 'border-[#E2E8F0] bg-white text-slate-700 hover:bg-slate-50',
                    )}
                  >
                    {opt.label}
                  </button>
                )
              })}
            </div>
          ) : (
            <div className="max-w-sm">
              <Select
                id={`param-${param.parameterDefId}`}
                disabled={disabled}
                value={value.codeValue}
                onChange={(e) =>
                  onChange({
                    ...value,
                    codeValue: e.target.value,
                    abnormalFlag: 'NORMAL',
                  })
                }
                options={[
                  { value: '', label: '— Chọn giá trị —' },
                  ...enumOptions.map((opt) => ({
                    value: opt.code,
                    label: opt.label,
                  })),
                ]}
              />
            </div>
          )}
        </div>
      )}

      {/* Optional inline note */}
      {showNote && (
        <div className="mt-2 border-t border-slate-100 pt-2">
          <input
            type="text"
            disabled={disabled}
            value={value.note}
            onChange={(e) => onChange({ ...value, note: e.target.value })}
            placeholder="Ghi chú riêng cho chỉ tiêu này (tùy chọn)..."
            className="h-7.5 w-full rounded-md border border-[#E2E8F0] bg-[#FAFBFC] px-2.5 text-xs text-slate-800 placeholder:text-slate-400 focus:border-[#0F766E] focus:bg-white focus:outline-none disabled:opacity-60"
          />
        </div>
      )}
    </div>
  )
}
