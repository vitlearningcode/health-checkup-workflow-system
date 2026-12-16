import { zodResolver } from '@hookform/resolvers/zod'
import { FileCheck2, GitBranch, Plus, Trash2 } from 'lucide-react'
import { useMemo, useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { extractApiErrorMessage } from '../../../shared/api/problemDetails'
import {
  Alert,
  Badge,
  Button,
  ConfirmDialog,
  Input,
  Modal,
  PageLoader,
  Select,
  useToast,
} from '../../../shared/components/ui'
import { formatDate, getTodayIsoDate } from '../../../shared/utils/format'
import {
  useAssignPractitionerSpecialtyMutation,
  usePractitionerSpecialtiesQuery,
  useRemovePractitionerSpecialtyMutation,
  useSpecialtiesQuery,
} from '../hooks'
import {
  assignPractitionerSpecialtySchema,
  type AssignPractitionerSpecialtyFormValues,
} from '../schemas'
import type {
  PractitionerDto,
  PractitionerSpecialtyAssignmentDto,
  SpecialtyDto,
} from '../types'

export interface PractitionerAssignmentsDrawerProps {
  practitioner: PractitionerDto | null
  onClose: () => void
}

export function PractitionerAssignmentsDrawer({
  practitioner,
  onClose,
}: PractitionerAssignmentsDrawerProps) {
  const toast = useToast()
  const practitionerId = practitioner?.id ?? ''

  const assignmentsQuery = usePractitionerSpecialtiesQuery(practitioner?.id ?? null)
  const specialtiesTreeQuery = useSpecialtiesQuery({ tree: true, activeOnly: true })
  const assignMutation = useAssignPractitionerSpecialtyMutation(practitionerId)
  const removeMutation = useRemovePractitionerSpecialtyMutation(practitionerId)

  const [submitError, setSubmitError] = useState<string | null>(null)
  const [removingItem, setRemovingItem] =
    useState<PractitionerSpecialtyAssignmentDto | null>(null)

  const {
    register,
    handleSubmit,
    reset,
    control,
    formState: { errors },
  } = useForm<AssignPractitionerSpecialtyFormValues>({
    resolver: zodResolver(assignPractitionerSpecialtySchema),
    defaultValues: {
      specialtyId: '',
      assignmentDecisionNo: '',
      effectiveFrom: getTodayIsoDate(),
      effectiveTo: '',
      isActive: true,
    },
  })

  const selectedSpecialtyId = useWatch({ control, name: 'specialtyId' })

  const { flatMap, parentRoots, standaloneLeaves } = useMemo(() => {
    const roots = specialtiesTreeQuery.data ?? []
    const map = new Map<string, SpecialtyDto>()
    const parents: SpecialtyDto[] = []
    const standalone: SpecialtyDto[] = []

    for (const root of roots) {
      map.set(root.id, root)
      if (!root.isLeaf) {
        parents.push(root)
        for (const child of root.children) {
          map.set(child.id, child)
        }
      } else {
        standalone.push(root)
      }
    }

    return { flatMap: map, parentRoots: parents, standaloneLeaves: standalone }
  }, [specialtiesTreeQuery.data])

  const selectedSpecialty = selectedSpecialtyId ? flatMap.get(selectedSpecialtyId) : undefined

  const onSubmit = async (values: AssignPractitionerSpecialtyFormValues) => {
    if (!practitioner) {
      return
    }
    setSubmitError(null)
    try {
      const assigned = await assignMutation.mutateAsync({
        specialtyId: values.specialtyId,
        assignmentDecisionNo: values.assignmentDecisionNo.trim(),
        effectiveFrom: values.effectiveFrom,
        effectiveTo: values.effectiveTo.trim() === '' ? null : values.effectiveTo.trim(),
        isActive: values.isActive,
      })
      toast.success(
        `Đã phân công "${assigned.specialtyName}" theo QĐ ${assigned.assignmentDecisionNo}.`,
      )
      reset({
        specialtyId: '',
        assignmentDecisionNo: values.assignmentDecisionNo,
        effectiveFrom: getTodayIsoDate(),
        effectiveTo: '',
        isActive: true,
      })
    } catch (err: unknown) {
      setSubmitError(
        extractApiErrorMessage(err, 'Không thể thêm văn bản phân công chuyên khoa.'),
      )
    }
  }

  const handleConfirmRemove = async () => {
    if (!removingItem) {
      return
    }
    try {
      await removeMutation.mutateAsync(removingItem.id)
      toast.success(`Đã thu hồi phân công chuyên khoa "${removingItem.specialtyName}".`)
      setRemovingItem(null)
    } catch (err: unknown) {
      toast.error(extractApiErrorMessage(err, 'Không thể thu hồi phân công chuyên khoa.'))
    }
  }

  const assignments = assignmentsQuery.data ?? []

  return (
    <>
      <Modal
        isOpen={Boolean(practitioner)}
        onClose={onClose}
        variant="drawer"
        size="xl"
        title={
          practitioner
            ? `Phân công chuyên khoa — ${practitioner.fullName} (${practitioner.practitionerCode})`
            : 'Phân công chuyên khoa'
        }
        description={
          practitioner
            ? `${practitioner.professionalTitle} • GPHN: ${practitioner.licenseNumber}`
            : undefined
        }
        footer={
          <Button variant="outline" onClick={onClose}>
            Đóng ngăn kéo
          </Button>
        }
      >
        <div className="space-y-6">
          {/* Add New Assignment Form */}
          <div className="rounded-xl border border-teal-200 bg-teal-50/40 p-4">
            <h3 className="flex items-center gap-2 text-sm font-semibold text-teal-950">
              <FileCheck2 className="h-4 w-4 text-teal-700" />
              Thêm văn bản phân công chuyên khoa mới
            </h3>
            <p className="mt-0.5 text-xs text-slate-600">
              Có thể phân công vào nhóm khoa cha <span className="font-semibold">NOI</span> (ký cả 8
              mục con Nội khoa a–h) hoặc gán từng chuyên khoa lá riêng biệt.
            </p>

            {submitError && (
              <Alert variant="error" title="Không thể phân công" className="mt-3">
                {submitError}
              </Alert>
            )}

            <form onSubmit={handleSubmit(onSubmit)} noValidate className="mt-3.5 space-y-3.5">
              <Select
                id="assign-specialty"
                label="Chuyên khoa được phân công"
                required
                error={errors.specialtyId?.message}
                {...register('specialtyId')}
              >
                <option value="">— Chọn nhóm khoa cha hoặc chuyên khoa lá —</option>
                {parentRoots.map((parent) => (
                  <optgroup
                    key={parent.id}
                    label={`Nhóm khoa cha: ${parent.name} (${parent.code})`}
                  >
                    <option value={parent.id}>
                      ★ {parent.code} — {parent.name} (Ký được cả 8 mục con a–h)
                    </option>
                    {parent.children.map((child) => (
                      <option key={child.id} value={child.id}>
                        ↳ {child.name} ({child.code})
                      </option>
                    ))}
                  </optgroup>
                ))}
                {standaloneLeaves.length > 0 && (
                  <optgroup label="Chuyên khoa độc lập">
                    {standaloneLeaves.map((leaf) => (
                      <option key={leaf.id} value={leaf.id}>
                        {leaf.name} ({leaf.code})
                      </option>
                    ))}
                  </optgroup>
                )}
              </Select>

              {selectedSpecialty && !selectedSpecialty.isLeaf && (
                <Alert variant="info" title="Phân quyền kế thừa nhóm khoa cha (NOI)">
                  Nhân sự được gán vào <strong>{selectedSpecialty.name}</strong> sẽ tự động có thẩm
                  quyền khám và ký kết quả cho <strong>cả 8 mục con a–h</strong> thuộc Nội khoa
                  trên Giấy KSK Mẫu 03.
                </Alert>
              )}

              <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
                <Input
                  id="assign-decision"
                  label="Số văn bản / QĐ phân công"
                  placeholder="VD: QĐ-105/2026-KSK"
                  required
                  error={errors.assignmentDecisionNo?.message}
                  {...register('assignmentDecisionNo')}
                />

                <Input
                  id="assign-from"
                  type="date"
                  label="Hiệu lực từ ngày"
                  required
                  error={errors.effectiveFrom?.message}
                  {...register('effectiveFrom')}
                />

                <Input
                  id="assign-to"
                  type="date"
                  label="Hiệu lực đến (tùy chọn)"
                  error={errors.effectiveTo?.message}
                  {...register('effectiveTo')}
                />
              </div>

              <div className="flex flex-wrap items-center justify-between gap-3 pt-1">
                <label className="flex items-center gap-2 text-xs font-medium text-slate-700">
                  <input
                    type="checkbox"
                    className="h-4 w-4 rounded border-slate-300 text-teal-700 focus:ring-teal-600"
                    {...register('isActive')}
                  />
                  <span>Văn bản đang có hiệu lực thi hành</span>
                </label>

                <Button
                  type="submit"
                  variant="primary"
                  size="sm"
                  leftIcon={<Plus className="h-4 w-4" />}
                  isLoading={assignMutation.isPending}
                >
                  Lưu văn bản phân công
                </Button>
              </div>
            </form>
          </div>

          {/* Current Assignments List */}
          <div className="space-y-3">
            <div className="flex items-center justify-between">
              <h3 className="text-sm font-semibold text-slate-900">
                Danh sách văn bản phân công hiện có ({assignments.length})
              </h3>
            </div>

            {assignmentsQuery.isLoading ? (
              <PageLoader message="Đang tải danh sách phân công..." />
            ) : assignmentsQuery.isError ? (
              <Alert variant="error">{extractApiErrorMessage(assignmentsQuery.error)}</Alert>
            ) : assignments.length === 0 ? (
              <div className="rounded-xl border border-dashed border-slate-300 bg-slate-50 p-6 text-center">
                <GitBranch className="mx-auto h-6 w-6 text-slate-400" />
                <p className="mt-2 text-xs font-semibold text-slate-700">
                  Chưa có văn bản phân công chuyên khoa nào
                </p>
                <p className="mt-0.5 text-xs text-slate-500">
                  Sử dụng biểu mẫu phía trên để cấp quyền bàn khám chuyên khoa cho nhân sự.
                </p>
              </div>
            ) : (
              <div className="space-y-2.5">
                {assignments.map((item) => (
                  <div
                    key={item.id}
                    className="flex flex-wrap items-start justify-between gap-3 rounded-xl border border-slate-200 bg-white p-3.5 shadow-2xs"
                  >
                    <div className="space-y-1">
                      <div className="flex flex-wrap items-center gap-2">
                        <span className="text-sm font-semibold text-slate-900">
                          {item.specialtyName}
                        </span>
                        <Badge variant="info" className="font-mono">
                          {item.specialtyCode}
                        </Badge>
                        {!item.specialtyIsLeaf && (
                          <Badge variant="teal">Khoa cha • Ký được cả 8 mục con a–h</Badge>
                        )}
                        <Badge variant={item.isActive ? 'active' : 'retired'}>
                          {item.isActive ? 'Đang hiệu lực' : 'Ngừng hiệu lực'}
                        </Badge>
                      </div>
                      <p className="text-xs text-slate-600">
                        Số văn bản:{' '}
                        <span className="font-mono font-semibold text-slate-800">
                          {item.assignmentDecisionNo}
                        </span>{' '}
                        • Thời hạn: <span className="font-medium">{formatDate(item.effectiveFrom)}</span>{' '}
                        →{' '}
                        <span className="font-medium">
                          {item.effectiveTo ? formatDate(item.effectiveTo) : 'Không thời hạn'}
                        </span>
                      </p>
                    </div>

                    <Button
                      variant="ghost"
                      size="xs"
                      className="text-rose-600 hover:bg-rose-50 hover:text-rose-700"
                      leftIcon={<Trash2 className="h-3.5 w-3.5" />}
                      onClick={() => setRemovingItem(item)}
                    >
                      Thu hồi
                    </Button>
                  </div>
                ))}
              </div>
            )}
          </div>
        </div>
      </Modal>

      <ConfirmDialog
        isOpen={Boolean(removingItem)}
        onClose={() => setRemovingItem(null)}
        onConfirm={handleConfirmRemove}
        isLoading={removeMutation.isPending}
        title="Thu hồi phân công chuyên khoa"
        confirmText="Xác nhận thu hồi"
        confirmVariant="danger"
        message={
          removingItem ? (
            <span>
              Thu hồi phân công chuyên khoa <strong>{removingItem.specialtyName}</strong> (QĐ:{' '}
              <span className="font-mono font-semibold">{removingItem.assignmentDecisionNo}</span>)
              của nhân sự <strong>{practitioner?.fullName}</strong>?
            </span>
          ) : null
        }
      />
    </>
  )
}
