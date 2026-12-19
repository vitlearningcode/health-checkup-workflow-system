import { zodResolver } from '@hookform/resolvers/zod'
import { useMemo, useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { extractApiErrorMessage } from '../../../shared/api/problemDetails'
import { Alert, Button, Input, Modal, Select, useToast } from '../../../shared/components/ui'
import {
  BLOOD_TYPES,
  CITIZEN_ID_TYPES,
  CITIZEN_ID_TYPE_LABELS,
  PATIENT_GENDERS,
  PATIENT_GENDER_LABELS,
} from '../../../shared/constants/domain'
import { useCreatePatientMutation, useUpdatePatientMutation } from '../hooks'
import { upsertPatientSchema, type UpsertPatientFormValues } from '../schemas'
import type { PatientDto, UpsertPatientRequest } from '../types'

export interface PatientFormModalProps {
  isOpen: boolean
  onClose: () => void
  editingPatient: PatientDto | null
  initialSearchText?: string
  onSaved?: (patient: PatientDto) => void
}

export function PatientFormModal({
  isOpen,
  onClose,
  editingPatient,
  initialSearchText,
  onSaved,
}: PatientFormModalProps) {
  if (!isOpen) {
    return null
  }

  return (
    <PatientFormModalInner
      key={editingPatient?.id ?? `new-patient-${initialSearchText ?? ''}`}
      onClose={onClose}
      editingPatient={editingPatient}
      initialSearchText={initialSearchText}
      onSaved={onSaved}
    />
  )
}

function PatientFormModalInner({
  onClose,
  editingPatient,
  initialSearchText,
  onSaved,
}: {
  onClose: () => void
  editingPatient: PatientDto | null
  initialSearchText?: string
  onSaved?: (patient: PatientDto) => void
}) {
  const toast = useToast()
  const createMutation = useCreatePatientMutation()
  const updateMutation = useUpdatePatientMutation()
  const [submitError, setSubmitError] = useState<string | null>(null)

  const isEditing = Boolean(editingPatient)
  const isSubmitting = createMutation.isPending || updateMutation.isPending

  const initialValues = useMemo<UpsertPatientFormValues>(() => {
    if (editingPatient) {
      return {
        citizenIdType: editingPatient.citizenIdType,
        nationalityCode: editingPatient.nationalityCode,
        citizenId: editingPatient.citizenId,
        citizenIdIssuedDate: editingPatient.citizenIdIssuedDate ?? '',
        citizenIdIssuedPlace: editingPatient.citizenIdIssuedPlace ?? '',
        fullName: editingPatient.fullName,
        dateOfBirth: editingPatient.dateOfBirth,
        gender: editingPatient.gender,
        ethnicity: editingPatient.ethnicity ?? '',
        bloodType: editingPatient.bloodType ?? '',
        phoneNumber: editingPatient.phoneNumber ?? '',
        currentProvince: editingPatient.currentProvince ?? '',
        currentWard: editingPatient.currentWard ?? '',
        currentStreetAddress: editingPatient.currentStreetAddress ?? '',
        occupation: editingPatient.occupation ?? '',
        workplaceName: editingPatient.workplaceName ?? '',
      }
    }

    const seed = initialSearchText?.trim() ?? ''
    const looksLikeDigits = /^\d{9,12}$/.test(seed)
    const looksLikePhone = /^0\d{8,10}$/.test(seed)

    return {
      citizenIdType: 'CCCD',
      nationalityCode: 'VN',
      citizenId: looksLikeDigits && !looksLikePhone ? seed : '',
      citizenIdIssuedDate: '',
      citizenIdIssuedPlace: 'Cục Cảnh sát QLHC về TTXH',
      fullName: !looksLikeDigits && !looksLikePhone ? seed : '',
      dateOfBirth: '1995-01-01',
      gender: 'MALE',
      ethnicity: 'Kinh',
      bloodType: '',
      phoneNumber: looksLikePhone ? seed : '',
      currentProvince: 'Tỉnh An Giang',
      currentWard: '',
      currentStreetAddress: '',
      occupation: '',
      workplaceName: '',
    }
  }, [editingPatient, initialSearchText])

  const {
    register,
    handleSubmit,
    control,
    formState: { errors },
  } = useForm<UpsertPatientFormValues>({
    resolver: zodResolver(upsertPatientSchema),
    values: initialValues,
  })

  const citizenIdType = useWatch({ control, name: 'citizenIdType' })

  const onSubmit = async (values: UpsertPatientFormValues) => {
    setSubmitError(null)
    const payload: UpsertPatientRequest = {
      citizenIdType: values.citizenIdType,
      nationalityCode: values.nationalityCode.trim().toUpperCase(),
      citizenId: values.citizenId.trim(),
      citizenIdIssuedDate: values.citizenIdIssuedDate || null,
      citizenIdIssuedPlace: values.citizenIdIssuedPlace.trim() || null,
      fullName: values.fullName.trim(),
      dateOfBirth: values.dateOfBirth,
      gender: values.gender,
      ethnicity: values.ethnicity.trim() || null,
      bloodType: values.bloodType.trim().toUpperCase() || null,
      phoneNumber: values.phoneNumber.trim() || null,
      currentProvince: values.currentProvince.trim(),
      currentWard: values.currentWard.trim(),
      currentStreetAddress: values.currentStreetAddress.trim() || null,
      occupation: values.occupation.trim() || null,
      workplaceName: values.workplaceName.trim() || null,
      latestPortraitUrl: editingPatient?.latestPortraitUrl ?? null,
    }

    try {
      const saved = editingPatient
        ? await updateMutation.mutateAsync({ id: editingPatient.id, payload })
        : await createMutation.mutateAsync(payload)

      toast.success(
        editingPatient
          ? `Đã cập nhật hành chính cho "${saved.fullName}".`
          : `Đã tạo hồ sơ bệnh nhân "${saved.fullName}".`,
      )
      onSaved?.(saved)
      onClose()
    } catch (err: unknown) {
      setSubmitError(extractApiErrorMessage(err, 'Không thể lưu thông tin bệnh nhân.'))
    }
  }

  return (
    <Modal
      isOpen
      onClose={onClose}
      title={
        isEditing
          ? `Cập nhật hành chính bệnh nhân — ${editingPatient?.fullName}`
          : 'Tạo hồ sơ bệnh nhân mới'
      }
      description="Nhập định danh CCCD 12 số (hoặc Hộ chiếu) và địa chỉ hành chính 2 cấp (Tỉnh/Thành phố, Xã/Phường)."
      size="xl"
      preventClose={isSubmitting}
      footer={
        <>
          <Button variant="outline" onClick={onClose} disabled={isSubmitting}>
            Hủy bỏ
          </Button>
          <Button
            type="submit"
            form="patient-upsert-form"
            variant="primary"
            isLoading={isSubmitting}
          >
            {isEditing ? 'Lưu thay đổi' : 'Tạo bệnh nhân'}
          </Button>
        </>
      }
    >
      <form
        id="patient-upsert-form"
        onSubmit={handleSubmit(onSubmit)}
        noValidate
        className="space-y-4"
      >
        {submitError && (
          <Alert variant="error" title="Không thể lưu bệnh nhân">
            {submitError}
          </Alert>
        )}

        <div className="grid grid-cols-1 gap-3.5 sm:grid-cols-3">
          <Select
            id="pat-id-type"
            label="Loại giấy tờ"
            required
            options={CITIZEN_ID_TYPES.map((t) => ({
              value: t,
              label: CITIZEN_ID_TYPE_LABELS[t],
            }))}
            error={errors.citizenIdType?.message}
            {...register('citizenIdType')}
          />

          <Input
            id="pat-nationality"
            label="Mã quốc tịch (ISO-2)"
            placeholder="VN"
            maxLength={2}
            className="font-mono uppercase"
            required
            error={errors.nationalityCode?.message}
            {...register('nationalityCode')}
          />

          <Input
            id="pat-citizen-id"
            label={
              citizenIdType === 'PASSPORT' ? 'Số hộ chiếu' : 'Số CCCD / Định danh (12 số)'
            }
            placeholder={citizenIdType === 'PASSPORT' ? 'VD: C1234567' : 'VD: 089203001122'}
            className="font-mono"
            required
            error={errors.citizenId?.message}
            {...register('citizenId')}
          />
        </div>

        <div className="grid grid-cols-1 gap-3.5 sm:grid-cols-3">
          <Input
            id="pat-fullname"
            label="Họ và tên"
            placeholder="VD: Nguyễn Văn An"
            required
            className="sm:col-span-2"
            error={errors.fullName?.message}
            {...register('fullName')}
          />

          <Select
            id="pat-gender"
            label="Giới tính"
            required
            options={PATIENT_GENDERS.map((g) => ({
              value: g,
              label: PATIENT_GENDER_LABELS[g],
            }))}
            error={errors.gender?.message}
            {...register('gender')}
          />
        </div>

        <div className="grid grid-cols-1 gap-3.5 sm:grid-cols-3">
          <Input
            id="pat-dob"
            type="date"
            label="Ngày sinh"
            required
            error={errors.dateOfBirth?.message}
            {...register('dateOfBirth')}
          />

          <Input
            id="pat-issued-date"
            type="date"
            label="Ngày cấp giấy tờ"
            error={errors.citizenIdIssuedDate?.message}
            {...register('citizenIdIssuedDate')}
          />

          <Input
            id="pat-phone"
            label="Số điện thoại"
            placeholder="VD: 0912345678"
            className="font-mono"
            error={errors.phoneNumber?.message}
            {...register('phoneNumber')}
          />
        </div>

        <div className="grid grid-cols-1 gap-3.5 sm:grid-cols-3">
          <Input
            id="pat-issued-place"
            label="Nơi cấp giấy tờ"
            placeholder="Cục Cảnh sát QLHC về TTXH"
            error={errors.citizenIdIssuedPlace?.message}
            {...register('citizenIdIssuedPlace')}
          />

          <Input
            id="pat-ethnicity"
            label="Dân tộc"
            placeholder="Kinh"
            error={errors.ethnicity?.message}
            {...register('ethnicity')}
          />

          <Select
            id="pat-blood"
            label="Nhóm máu"
            options={[
              { value: '', label: '— Chưa rõ —' },
              ...BLOOD_TYPES.map((b) => ({ value: b, label: b })),
            ]}
            error={errors.bloodType?.message}
            {...register('bloodType')}
          />
        </div>

        <div className="rounded-md border border-[#E2E8F0] bg-[#FAFBFC] p-3.5 space-y-3">
          <p className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            Địa chỉ cư trú hiện tại (Hành chính 2 cấp)
          </p>
          <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
            <Input
              id="pat-province"
              label="Tỉnh / Thành phố"
              placeholder="VD: Tỉnh An Giang"
              required
              error={errors.currentProvince?.message}
              {...register('currentProvince')}
            />

            <Input
              id="pat-ward"
              label="Xã / Phường"
              placeholder="VD: Phường Mỹ Bình"
              required
              error={errors.currentWard?.message}
              {...register('currentWard')}
            />
          </div>
          <Input
            id="pat-street"
            label="Số nhà, đường / ấp"
            placeholder="VD: 124 Đường Lương Văn Can"
            error={errors.currentStreetAddress?.message}
            {...register('currentStreetAddress')}
          />
        </div>

        <div className="grid grid-cols-1 gap-3.5 sm:grid-cols-2">
          <Input
            id="pat-occupation"
            label="Nghề nghiệp"
            placeholder="VD: Nhân viên văn phòng"
            error={errors.occupation?.message}
            {...register('occupation')}
          />

          <Input
            id="pat-workplace"
            label="Nơi làm việc / học tập"
            placeholder="VD: Công ty TNHH..."
            error={errors.workplaceName?.message}
            {...register('workplaceName')}
          />
        </div>
      </form>
    </Modal>
  )
}
