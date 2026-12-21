import { Plus, Sparkles, Trash2 } from 'lucide-react'
import { useState } from 'react'
import { Button } from '../../../shared/components/ui'
import {
  CLINICAL_ABNORMAL_FLAGS,
  CLINICAL_ABNORMAL_FLAG_LABELS,
  type ClinicalAbnormalFlag,
  type PatientGender,
} from '../../../shared/constants/domain'
import { cn } from '../../../shared/utils/cn'
import {
  getPanelStarterRows,
  isValidJsonContainerText,
  parsePanelJsonToRows,
  serializeRowsToPanelJson,
} from '../schemas'
import type { PanelJsonMetricRow } from '../types'

export interface PanelJsonStructuredEditorProps {
  rows: PanelJsonMetricRow[]
  onChange: (nextRows: PanelJsonMetricRow[]) => void
  serviceCode: string
  patientGender: PatientGender
  disabled?: boolean
}

type EditorMode = 'TABLE' | 'JSON'

export function PanelJsonStructuredEditor({
  rows,
  onChange,
  serviceCode,
  patientGender,
  disabled = false,
}: PanelJsonStructuredEditorProps) {
  const [mode, setMode] = useState<EditorMode>('TABLE')
  const [rawJsonDraft, setRawJsonDraft] = useState('')
  const [jsonError, setJsonError] = useState<string | null>(null)

  const switchToJson = () => {
    setRawJsonDraft(JSON.stringify(JSON.parse(serializeRowsToPanelJson(rows)), null, 2))
    setJsonError(null)
    setMode('JSON')
  }

  const switchToTable = () => {
    if (!isValidJsonContainerText(rawJsonDraft)) {
      setJsonError('JSON không hợp lệ — cần là đối tượng {...} hoặc mảng [...] trước khi chuyển về bảng.')
      return
    }
    const parsed = parsePanelJsonToRows(rawJsonDraft, serviceCode, patientGender)
    onChange(parsed)
    setJsonError(null)
    setMode('TABLE')
  }

  const handleRawJsonChange = (text: string) => {
    setRawJsonDraft(text)
    if (text.trim() === '') {
      setJsonError('Vui lòng nhập đối tượng hoặc mảng JSON.')
      return
    }
    if (!isValidJsonContainerText(text)) {
      setJsonError('Cú pháp JSON chưa hợp lệ.')
      return
    }
    setJsonError(null)
    onChange(parsePanelJsonToRows(text, serviceCode, patientGender))
  }

  const updateRow = (index: number, patch: Partial<PanelJsonMetricRow>) => {
    const next = rows.map((row, idx) => (idx === index ? { ...row, ...patch } : row))
    onChange(next)
  }

  const addRow = () => {
    onChange([...rows, { key: '', value: '', unit: '', refRange: '', flag: 'NORMAL' }])
  }

  const removeRow = (index: number) => {
    onChange(rows.filter((_, idx) => idx !== index))
  }

  const applyStarterPreset = (presetCode: string) => {
    onChange(getPanelStarterRows(presetCode, patientGender))
  }

  return (
    <div className="space-y-2.5 rounded-md border border-[#E2E8F0] bg-[#FAFBFC] p-3">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div className="inline-flex rounded-md border border-[#E2E8F0] bg-white p-0.5">
          <button
            type="button"
            onClick={() => (mode === 'JSON' ? switchToTable() : undefined)}
            className={cn(
              'rounded-sm px-2.5 py-1 text-[11.5px] font-medium transition-colors',
              mode === 'TABLE'
                ? 'bg-[#F0FDFA] font-semibold text-[#0F766E]'
                : 'text-slate-600 hover:text-slate-900',
            )}
          >
            Bảng cấu trúc
          </button>
          <button
            type="button"
            onClick={() => (mode === 'TABLE' ? switchToJson() : undefined)}
            className={cn(
              'rounded-sm px-2.5 py-1 text-[11.5px] font-medium transition-colors',
              mode === 'JSON'
                ? 'bg-[#F0FDFA] font-semibold text-[#0F766E]'
                : 'text-slate-600 hover:text-slate-900',
            )}
          >
            Xem / Chỉnh JSON
          </button>
        </div>

        {!disabled && mode === 'TABLE' && (
          <div className="flex flex-wrap items-center gap-1.5">
            <Button
              variant="outline"
              size="xs"
              leftIcon={<Sparkles className="h-3 w-3 text-[#0F766E]" />}
              onClick={() =>
                applyStarterPreset(
                  serviceCode.toUpperCase().includes('URINE') ? 'CLS_URINE' : 'CLS_CBC',
                )
              }
            >
              {serviceCode.toUpperCase().includes('URINE')
                ? 'Nạp mẫu Nước tiểu'
                : 'Nạp mẫu Công thức máu'}
            </Button>
            <Button
              variant="secondary"
              size="xs"
              leftIcon={<Plus className="h-3 w-3" />}
              onClick={addRow}
            >
              Thêm chỉ số
            </Button>
          </div>
        )}
      </div>

      {mode === 'TABLE' ? (
        <div className="overflow-x-auto rounded-md border border-[#E2E8F0] bg-white">
          <table className="w-full border-collapse text-left text-xs">
            <thead className="border-b border-[#E2E8F0] bg-[#F8FAFC] text-[10.5px] font-semibold tracking-wider text-slate-500 uppercase">
              <tr>
                <th className="px-2.5 py-2">Mã chỉ số</th>
                <th className="px-2.5 py-2">Giá trị</th>
                <th className="px-2.5 py-2">Đơn vị</th>
                <th className="px-2.5 py-2">Tham chiếu</th>
                <th className="px-2.5 py-2">Cờ</th>
                {!disabled && <th className="w-9 px-2 py-2" />}
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {rows.length === 0 ? (
                <tr>
                  <td
                    colSpan={disabled ? 5 : 6}
                    className="px-3 py-4 text-center text-xs text-slate-500"
                  >
                    Chưa có chỉ số con. Bấm <strong>Thêm chỉ số</strong> hoặc nạp mẫu nhanh.
                  </td>
                </tr>
              ) : (
                rows.map((row, idx) => (
                  <tr
                    key={`${idx}-${row.key}`}
                    className={cn(row.flag !== 'NORMAL' && 'bg-amber-50/35')}
                  >
                    <td className="px-2 py-1.5">
                      <input
                        type="text"
                        disabled={disabled}
                        value={row.key}
                        onChange={(e) => updateRow(idx, { key: e.target.value })}
                        placeholder="wbc"
                        className="h-7.5 w-24 rounded-sm border border-[#E2E8F0] bg-white px-2 font-mono text-xs text-slate-900 focus:border-[#0F766E] focus:outline-none disabled:bg-slate-100"
                      />
                    </td>
                    <td className="px-2 py-1.5">
                      <input
                        type="text"
                        disabled={disabled}
                        value={row.value}
                        onChange={(e) => updateRow(idx, { value: e.target.value })}
                        placeholder="VD: 6.8"
                        className="h-7.5 w-24 rounded-sm border border-[#E2E8F0] bg-white px-2 font-mono text-xs text-slate-900 tabular-nums focus:border-[#0F766E] focus:outline-none disabled:bg-slate-100"
                      />
                    </td>
                    <td className="px-2 py-1.5">
                      <input
                        type="text"
                        disabled={disabled}
                        value={row.unit}
                        onChange={(e) => updateRow(idx, { unit: e.target.value })}
                        placeholder="G/L"
                        className="h-7.5 w-16 rounded-sm border border-[#E2E8F0] bg-white px-2 font-mono text-xs text-slate-700 focus:border-[#0F766E] focus:outline-none disabled:bg-slate-100"
                      />
                    </td>
                    <td className="px-2 py-1.5">
                      <input
                        type="text"
                        disabled={disabled}
                        value={row.refRange}
                        onChange={(e) => updateRow(idx, { refRange: e.target.value })}
                        placeholder="4.0 - 10.0"
                        className="h-7.5 w-28 rounded-sm border border-[#E2E8F0] bg-white px-2 font-mono text-xs text-slate-600 tabular-nums focus:border-[#0F766E] focus:outline-none disabled:bg-slate-100"
                      />
                    </td>
                    <td className="px-2 py-1.5">
                      <select
                        disabled={disabled}
                        value={row.flag}
                        onChange={(e) =>
                          updateRow(idx, { flag: e.target.value as ClinicalAbnormalFlag })
                        }
                        className={cn(
                          'h-7.5 rounded-sm border bg-white px-1.5 text-[11.5px] font-medium focus:border-[#0F766E] focus:outline-none disabled:bg-slate-100',
                          row.flag === 'HIGH' || row.flag === 'CRITICAL' || row.flag === 'ABNORMAL'
                            ? 'border-red-300 text-red-700'
                            : row.flag === 'LOW'
                              ? 'border-amber-300 text-amber-800'
                              : 'border-[#E2E8F0] text-slate-700',
                        )}
                      >
                        {CLINICAL_ABNORMAL_FLAGS.map((f) => (
                          <option key={f} value={f}>
                            {CLINICAL_ABNORMAL_FLAG_LABELS[f]}
                          </option>
                        ))}
                      </select>
                    </td>
                    {!disabled && (
                      <td className="px-1.5 py-1.5 text-center">
                        <button
                          type="button"
                          aria-label="Xóa dòng chỉ số"
                          disabled={rows.length <= 1}
                          onClick={() => removeRow(idx)}
                          className="rounded-sm p-1 text-slate-400 hover:bg-red-50 hover:text-red-600 disabled:opacity-30"
                        >
                          <Trash2 className="h-3.5 w-3.5" />
                        </button>
                      </td>
                    )}
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      ) : (
        <div className="space-y-1.5">
          <textarea
            rows={10}
            disabled={disabled}
            value={rawJsonDraft}
            onChange={(e) => handleRawJsonChange(e.target.value)}
            className={cn(
              'w-full rounded-md border bg-white p-3 font-mono text-xs leading-relaxed text-slate-900 focus:outline-none disabled:bg-slate-100',
              jsonError ? 'border-red-400 focus:border-red-600' : 'border-[#E2E8F0] focus:border-[#0F766E]',
            )}
          />
          {jsonError && <p className="text-xs font-medium text-red-600">{jsonError}</p>}
        </div>
      )}
    </div>
  )
}
