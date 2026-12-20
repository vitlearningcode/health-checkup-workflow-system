import { ArrowLeft, Check, Edit2, Search, UserPlus } from 'lucide-react'
import { useMemo, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { extractApiErrorMessage } from '../../shared/api/problemDetails'
import {
  Alert,
  Button,
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
  Input,
  Select,
  useToast,
} from '../../shared/components/ui'
import {
  APPLICABLE_GENDER_LABELS,
  DIAGNOSTIC_CATEGORY_LABELS,
  EXAM_PURPOSE_LABELS,
  PATIENT_GENDER_LABELS,
  type ExamPurposeType,
} from '../../shared/constants/domain'
import { cn } from '../../shared/utils/cn'
import { formatCurrencyVnd, formatDate } from '../../shared/utils/format'
import { useDebouncedValue } from '../../shared/utils/useDebouncedValue'
import { useServicePackagesQuery } from '../catalog/hooks'
import { useDiagnosticServicesQuery } from '../diagnostics/hooks'
import { useSpecialtiesQuery } from '../iam/hooks'
import { MedicalHistoryForm } from './components/MedicalHistoryForm'
import { PatientFormModal } from './components/PatientFormModal'
import {
  usePatientDetailQuery,
  usePatientsQuery,
  useRegisterIndividualExamCaseMutation,
} from './hooks'
import {
  createDefaultMedicalHistory,
  normalizeMedicalHistoryForGender,
} from './medicalHistoryQuestions'
import { calculateAgeFromIsoDate, formatFullAddress } from './schemas'
import type {
  GuardianSnapshotDto,
  MedicalHistoryPayloadDto,
  PatientDto,
} from './types'

type IntakeMode = 'PACKAGE' | 'ON_DEMAND'
type PackagedPurpose = 'STUDY_OR_WORK' | 'PERIODIC'

export function IndividualReceptionPage() {
  const navigate = useNavigate()
  const toast = useToast()
  const [searchParams] = useSearchParams()
  const preselectedPatientId = searchParams.get('patientId') ?? undefined

  // Step 1: Patient selection & inline create/edit
  const [lookupInput, setLookupInput] = useState('')
  const debouncedLookup = useDebouncedValue(lookupInput, 250)
  const [selectedPatientOverride, setSelectedPatientOverride] = useState<PatientDto | null>(null)
  const [isPatientModalOpen, setIsPatientModalOpen] = useState(false)
  const [editingPatient, setEditingPatient] = useState<PatientDto | null>(null)

  const [hasGuardian, setHasGuardian] = useState(false)
  const [guardian, setGuardian] = useState<GuardianSnapshotDto>({
    fullName: '',
    relationship: '',
    citizenId: '',
    phoneNumber: '',
  })

  // Step 2: Mode, package & extra services
  const [intakeMode, setIntakeMode] = useState<IntakeMode>('PACKAGE')
  const [packagedPurpose, setPackagedPurpose] = useState<PackagedPurpose>('STUDY_OR_WORK')
  const [selectedPackageId, setSelectedPackageId] = useState('')
  const [extraSpecialtyIds, setExtraSpecialtyIds] = useState<string[]>([])
  const [extraDiagnosticIds, setExtraDiagnosticIds] = useState<string[]>([])
  const [requiresVitals, setRequiresVitals] = useState(true)
  const [subjectCategory, setSubjectCategory] = useState('')
  const [paymentSource, setPaymentSource] = useState('Tự chi trả')
  const [examReason, setExamReason] = useState('')
  const [consentAccepted, setConsentAccepted] = useState(true)

  // Step 3: 22-question medical history
  const [medicalHistory, setMedicalHistory] = useState<MedicalHistoryPayloadDto>(() =>
    createDefaultMedicalHistory(),
  )
  const [submitError, setSubmitError] = useState<string | null>(null)

  // Queries
  const preselectedQuery = usePatientDetailQuery(
    selectedPatientOverride ? undefined : preselectedPatientId,
  )
  const selectedPatient = selectedPatientOverride ?? preselectedQuery.data ?? null

  const lookupQuery = usePatientsQuery(
    { search: debouncedLookup.trim() || undefined },
    debouncedLookup.trim().length >= 2,
  )
  const packagesQuery = useServicePackagesQuery({
    purposeType: packagedPurpose,
    activeOnly: true,
  })
  const specialtiesQuery = useSpecialtiesQuery({
    onlyLeaf: true,
    activeOnly: true,
  })
  const diagnosticsQuery = useDiagnosticServicesQuery({
    activeOnly: true,
  })
  const registerMutation = useRegisterIndividualExamCaseMutation()

  const patientGender = selectedPatient?.gender ?? 'MALE'
  const patientAge = calculateAgeFromIsoDate(selectedPatient?.dateOfBirth)

  // Filter packages by patient gender compatibility
  const compatiblePackages = useMemo(() => {
    const all = packagesQuery.data ?? []
    if (!selectedPatient) {
      return all
    }
    return all.filter(
      (pkg) =>
        pkg.applicableGender === 'ALL' || pkg.applicableGender === selectedPatient.gender,
    )
  }, [packagesQuery.data, selectedPatient])

  const activeSelectedPackage = useMemo(() => {
    if (intakeMode !== 'PACKAGE') {
      return null
    }
    return compatiblePackages.find((p) => p.id === selectedPackageId) ?? null
  }, [intakeMode, compatiblePackages, selectedPackageId])

  // Package item IDs to exclude from extra picker (avoid duplicate conflicts)
  const packageSpecialtyIdSet = useMemo(() => {
    const set = new Set<string>()
    if (activeSelectedPackage) {
      for (const item of activeSelectedPackage.items) {
        if (item.itemType === 'CLINICAL_SPECIALTY' && item.specialtyId) {
          set.add(item.specialtyId)
        }
      }
    }
    return set
  }, [activeSelectedPackage])

  const packageDiagnosticIdSet = useMemo(() => {
    const set = new Set<string>()
    if (activeSelectedPackage) {
      for (const item of activeSelectedPackage.items) {
        if (item.itemType === 'DIAGNOSTIC_SERVICE' && item.diagnosticServiceId) {
          set.add(item.diagnosticServiceId)
        }
      }
    }
    return set
  }, [activeSelectedPackage])

  // Available leaf specialties filtered by gender (auto-hide SAN_PK for MALE) & excluding already-in-package
  const availableExtraSpecialties = useMemo(() => {
    const all = specialtiesQuery.data ?? []
    return all.filter((s) => {
      if (selectedPatient?.gender === 'MALE' && s.code === 'SAN_PK') {
        return false
      }
      if (intakeMode === 'PACKAGE' && packageSpecialtyIdSet.has(s.id)) {
        return false
      }
      return true
    })
  }, [specialtiesQuery.data, selectedPatient?.gender, intakeMode, packageSpecialtyIdSet])

  const availableExtraDiagnostics = useMemo(() => {
    const all = diagnosticsQuery.data ?? []
    return all.filter((d) => {
      if (intakeMode === 'PACKAGE' && packageDiagnosticIdSet.has(d.id)) {
        return false
      }
      return true
    })
  }, [diagnosticsQuery.data, intakeMode, packageDiagnosticIdSet])

  // Pricing summary calculation
  const selectedExtraSpecialties = useMemo(
    () => availableExtraSpecialties.filter((s) => extraSpecialtyIds.includes(s.id)),
    [availableExtraSpecialties, extraSpecialtyIds],
  )
  const selectedExtraDiagnostics = useMemo(
    () => availableExtraDiagnostics.filter((d) => extraDiagnosticIds.includes(d.id)),
    [availableExtraDiagnostics, extraDiagnosticIds],
  )

  const packagePrice = activeSelectedPackage?.basePrice ?? 0
  const extraStationsPrice = selectedExtraSpecialties.reduce((sum, s) => sum + s.defaultPrice, 0)
  const extraDiagnosticsPrice = selectedExtraDiagnostics.reduce((sum, d) => sum + d.defaultPrice, 0)
  const totalEstimatedPrice = packagePrice + extraStationsPrice + extraDiagnosticsPrice

  const visiblePackageItems = useMemo(() => {
    if (!activeSelectedPackage) {
      return []
    }
    return activeSelectedPackage.items.filter((item) => {
      if (
        selectedPatient?.gender === 'MALE' &&
        (item.applicableGender === 'FEMALE' || item.itemCode === 'SAN_PK')
      ) {
        return false
      }
      if (selectedPatient?.gender === 'FEMALE' && item.applicableGender === 'MALE') {
        return false
      }
      return true
    })
  }, [activeSelectedPackage, selectedPatient?.gender])

  const handleSelectPatient = (pat: PatientDto) => {
    setSelectedPatientOverride(pat)
    setLookupInput('')
    if (pat.gender === 'MALE') {
      // Remove SAN_PK if previously selected before switching patient gender
      const sanPkIds = new Set(
        (specialtiesQuery.data ?? []).filter((s) => s.code === 'SAN_PK').map((s) => s.id),
      )
      setExtraSpecialtyIds((prev) => prev.filter((id) => !sanPkIds.has(id)))
      setMedicalHistory((prev) => ({ ...prev, obstetricHistory: null }))
    }
    // Reset incompatible package selection if gender changed
    if (selectedPackageId) {
      const pkg = (packagesQuery.data ?? []).find((p) => p.id === selectedPackageId)
      if (pkg && pkg.applicableGender !== 'ALL' && pkg.applicableGender !== pat.gender) {
        setSelectedPackageId('')
      }
    }
  }

  const handleSwitchMode = (nextMode: IntakeMode) => {
    setIntakeMode(nextMode)
    setSubmitError(null)
    if (nextMode === 'ON_DEMAND') {
      setSelectedPackageId('')
      setRequiresVitals(false)
    } else {
      setRequiresVitals(true)
    }
  }

  const handleSwitchPurpose = (nextPurpose: PackagedPurpose) => {
    setPackagedPurpose(nextPurpose)
    setSelectedPackageId('')
    setExtraSpecialtyIds([])
    setExtraDiagnosticIds([])
  }

  const handleSelectPackage = (pkgId: string) => {
    setSelectedPackageId(pkgId)
    const pkg = compatiblePackages.find((p) => p.id === pkgId)
    if (pkg) {
      const specIds = new Set(
        pkg.items
          .filter((i) => i.itemType === 'CLINICAL_SPECIALTY' && i.specialtyId)
          .map((i) => i.specialtyId as string),
      )
      const diagIds = new Set(
        pkg.items
          .filter((i) => i.itemType === 'DIAGNOSTIC_SERVICE' && i.diagnosticServiceId)
          .map((i) => i.diagnosticServiceId as string),
      )
      setExtraSpecialtyIds((prev) => prev.filter((id) => !specIds.has(id)))
      setExtraDiagnosticIds((prev) => prev.filter((id) => !diagIds.has(id)))
    }
  }

  const toggleExtraSpecialty = (id: string) => {
    setExtraSpecialtyIds((prev) =>
      prev.includes(id) ? prev.filter((item) => item !== id) : [...prev, id],
    )
  }

  const toggleExtraDiagnostic = (id: string) => {
    setExtraDiagnosticIds((prev) =>
      prev.includes(id) ? prev.filter((item) => item !== id) : [...prev, id],
    )
  }

  const handleSubmitIntake = async () => {
    setSubmitError(null)

    if (!selectedPatient) {
      setSubmitError('Vui lòng tra cứu và chọn (hoặc tạo mới) bệnh nhân trước khi tạo hồ sơ.')
      return
    }

    if (intakeMode === 'PACKAGE' && !activeSelectedPackage) {
      setSubmitError('Vui lòng chọn một gói khám phù hợp với giới tính người khám.')
      return
    }

    if (
      intakeMode === 'ON_DEMAND' &&
      selectedExtraSpecialties.length + selectedExtraDiagnostics.length === 0
    ) {
      setSubmitError(
        'Khám theo yêu cầu (ON_DEMAND) phải chọn ít nhất 1 chuyên khoa lá hoặc 1 dịch vụ CLS.',
      )
      return
    }

    if (!consentAccepted) {
      setSubmitError('Người khám phải xác nhận đồng ý thực hiện khám sức khỏe.')
      return
    }

    if (hasGuardian && (!guardian.fullName.trim() || !guardian.relationship.trim())) {
      setSubmitError('Vui lòng nhập đầy đủ Họ tên và Quan hệ của người giám hộ.')
      return
    }

    const purposeType: ExamPurposeType =
      intakeMode === 'ON_DEMAND' ? 'ON_DEMAND' : packagedPurpose

    try {
      const created = await registerMutation.mutateAsync({
        patientId: selectedPatient.id,
        purposeType,
        servicePackageId: intakeMode === 'PACKAGE' ? activeSelectedPackage?.id ?? null : null,
        extraSpecialtyIds: selectedExtraSpecialties.map((s) => s.id),
        extraDiagnosticServiceIds: selectedExtraDiagnostics.map((d) => d.id),
        requiresVitals,
        subjectCategory: subjectCategory.trim() || null,
        paymentSource: paymentSource.trim() || 'Tự chi trả',
        examReason: examReason.trim() || null,
        guardianSnapshot: hasGuardian
          ? {
              fullName: guardian.fullName.trim(),
              relationship: guardian.relationship.trim(),
              citizenId: guardian.citizenId?.trim() || null,
              phoneNumber: guardian.phoneNumber?.trim() || null,
            }
          : null,
        portraitImageUrl: selectedPatient.latestPortraitUrl ?? null,
        medicalHistory: normalizeMedicalHistoryForGender(medicalHistory, selectedPatient.gender),
        consentAccepted: true,
      })

      toast.success(
        `Đã tạo hồ sơ ${created.caseCode}. Chuyển sang quầy Xác nhận thanh toán đầu vào để mở khám.`,
      )
      navigate(`/reception/cases/${created.id}`)
    } catch (err: unknown) {
      setSubmitError(extractApiErrorMessage(err, 'Không thể tạo hồ sơ tiếp nhận.'))
    }
  }

  const lookupResults = lookupQuery.data ?? []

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
          <h1 className="mt-1 text-xl font-bold tracking-tight text-slate-900">
            Tiếp nhận Cá nhân mới
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            Hồ sơ mới sẽ ở trạng thái <span className="font-mono font-medium">REGISTERED</span>{' '}
            (Chờ xác nhận thanh toán đầu vào) trước khi mở khóa vào các trạm khám.
          </p>
        </div>
      </div>

      {submitError && (
        <Alert variant="error" title="Không thể tạo hồ sơ tiếp nhận">
          {submitError}
        </Alert>
      )}

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-12">
        {/* Left Main Workflow (8 cols) */}
        <div className="space-y-4 lg:col-span-8">
          {/* Block 1: Patient Lookup */}
          <Card>
            <CardHeader>
              <div>
                <CardTitle>Bước 1 · Tra cứu &amp; Xác định Bệnh nhân</CardTitle>
                <CardDescription>
                  Tìm nhanh theo CCCD 12 số, SĐT hoặc Họ tên. Nếu chưa có trong hệ thống, tạo mới
                  ngay tại chỗ.
                </CardDescription>
              </div>
              <Button
                variant="outline"
                size="xs"
                leftIcon={<UserPlus className="h-3.5 w-3.5" />}
                onClick={() => {
                  setEditingPatient(null)
                  setIsPatientModalOpen(true)
                }}
              >
                Tạo bệnh nhân mới
              </Button>
            </CardHeader>

            <CardContent className="space-y-3.5">
              <div className="relative">
                <Input
                  placeholder="Nhập tối thiểu 2 ký tự: CCCD 12 số, số điện thoại hoặc họ tên..."
                  value={lookupInput}
                  onChange={(e) => setLookupInput(e.target.value)}
                  leftElement={<Search className="h-3.5 w-3.5" />}
                />

                {debouncedLookup.trim().length >= 2 && (
                  <div className="mt-2 overflow-hidden rounded-md border border-[#E2E8F0] bg-white">
                    {lookupQuery.isFetching ? (
                      <p className="px-3.5 py-2.5 text-xs text-slate-500">Đang tra cứu...</p>
                    ) : lookupResults.length === 0 ? (
                      <div className="flex flex-wrap items-center justify-between gap-2 px-3.5 py-2.5 text-xs text-slate-600">
                        <span>
                          Không tìm thấy bệnh nhân khớp với &ldquo;{debouncedLookup.trim()}&rdquo;.
                        </span>
                        <Button
                          variant="secondary"
                          size="xs"
                          leftIcon={<UserPlus className="h-3 w-3" />}
                          onClick={() => {
                            setEditingPatient(null)
                            setIsPatientModalOpen(true)
                          }}
                        >
                          Tạo mới từ từ khóa này
                        </Button>
                      </div>
                    ) : (
                      <ul className="max-h-56 divide-y divide-slate-100 overflow-y-auto">
                        {lookupResults.map((pat) => (
                          <li key={pat.id}>
                            <button
                              type="button"
                              onClick={() => handleSelectPatient(pat)}
                              className="flex w-full items-center justify-between gap-3 px-3.5 py-2 text-left text-[13px] transition-colors hover:bg-[#F0FDFA]"
                            >
                              <div className="min-w-0">
                                <p className="truncate font-semibold text-slate-900">
                                  {pat.fullName}
                                </p>
                                <p className="font-mono text-[11.5px] text-slate-500 tabular-nums">
                                  {pat.citizenId}
                                  <span className="mx-1.5 text-slate-300">·</span>
                                  {PATIENT_GENDER_LABELS[pat.gender]}
                                  <span className="mx-1.5 text-slate-300">·</span>
                                  {formatDate(pat.dateOfBirth)}
                                  {pat.phoneNumber ? ` · ${pat.phoneNumber}` : ''}
                                </p>
                              </div>
                              <span className="shrink-0 text-xs font-medium text-[#0F766E]">
                                Chọn
                              </span>
                            </button>
                          </li>
                        ))}
                      </ul>
                    )}
                  </div>
                )}
              </div>

              {selectedPatient ? (
                <div className="rounded-md border border-[#0F766E]/35 bg-[#F0FDFA]/60 p-3.5">
                  <div className="flex flex-wrap items-start justify-between gap-3">
                    <div className="space-y-1">
                      <div className="flex flex-wrap items-center gap-2">
                        <span className="text-[14px] font-bold text-slate-900">
                          {selectedPatient.fullName}
                        </span>
                        <span className="font-mono text-xs text-slate-600">
                          {PATIENT_GENDER_LABELS[selectedPatient.gender]}
                          {patientAge !== null ? ` · ${patientAge} tuổi` : ''}
                        </span>
                      </div>
                      <p className="font-mono text-xs text-slate-700 tabular-nums">
                        {selectedPatient.citizenIdType}: {selectedPatient.citizenId}
                        <span className="mx-1.5 text-slate-300">·</span>
                        NS: {formatDate(selectedPatient.dateOfBirth)}
                        {selectedPatient.phoneNumber ? ` · SĐT: ${selectedPatient.phoneNumber}` : ''}
                      </p>
                      <p className="text-xs text-slate-600">
                        Địa chỉ:{' '}
                        {formatFullAddress(
                          selectedPatient.currentStreetAddress,
                          selectedPatient.currentWard,
                          selectedPatient.currentProvince,
                        )}
                      </p>
                    </div>

                    <Button
                      variant="outline"
                      size="xs"
                      leftIcon={<Edit2 className="h-3 w-3" />}
                      onClick={() => {
                        setEditingPatient(selectedPatient)
                        setIsPatientModalOpen(true)
                      }}
                    >
                      Cập nhật hành chính
                    </Button>
                  </div>
                </div>
              ) : (
                <div className="rounded-md border border-dashed border-slate-300 bg-[#FAFBFC] px-4 py-3 text-xs text-slate-500">
                  Chưa chọn bệnh nhân. Vui lòng tra cứu theo CCCD/SĐT/Họ tên hoặc bấm{' '}
                  <strong>Tạo bệnh nhân mới</strong>.
                </div>
              )}

              {/* Optional Guardian Snapshot */}
              <div className="border-t border-slate-100 pt-3">
                <label className="flex items-center gap-2 text-xs font-medium text-slate-700">
                  <input
                    type="checkbox"
                    checked={hasGuardian}
                    onChange={(e) => setHasGuardian(e.target.checked)}
                    className="h-4 w-4 rounded-sm border-slate-300 text-[#0F766E] focus:ring-[#0F766E]"
                  />
                  <span>Kèm thông tin người giám hộ (nếu cần)</span>
                </label>

                {hasGuardian && (
                  <div className="mt-2.5 grid grid-cols-1 gap-3 sm:grid-cols-2">
                    <Input
                      label="Họ tên người giám hộ"
                      required
                      value={guardian.fullName}
                      onChange={(e) => setGuardian((g) => ({ ...g, fullName: e.target.value }))}
                    />
                    <Input
                      label="Mối quan hệ"
                      placeholder="VD: Cha, Mẹ, Người bảo hộ..."
                      required
                      value={guardian.relationship}
                      onChange={(e) => setGuardian((g) => ({ ...g, relationship: e.target.value }))}
                    />
                    <Input
                      label="CCCD người giám hộ"
                      className="font-mono"
                      value={guardian.citizenId ?? ''}
                      onChange={(e) => setGuardian((g) => ({ ...g, citizenId: e.target.value }))}
                    />
                    <Input
                      label="SĐT liên hệ"
                      className="font-mono"
                      value={guardian.phoneNumber ?? ''}
                      onChange={(e) => setGuardian((g) => ({ ...g, phoneNumber: e.target.value }))}
                    />
                  </div>
                )}
              </div>
            </CardContent>
          </Card>

          {/* Block 2: Mode, Package & Extras */}
          <Card>
            <CardHeader>
              <div>
                <CardTitle>Bước 2 · Chế độ khám, Gói dịch vụ &amp; Chọn thêm</CardTitle>
                <CardDescription>
                  Hệ thống tự ẩn mục không tương thích với giới tính (như Sản phụ khoa đối với Nam).
                </CardDescription>
              </div>
            </CardHeader>

            <CardContent className="space-y-4">
              {/* Mode selector */}
              <div className="grid grid-cols-1 gap-2.5 sm:grid-cols-2">
                <button
                  type="button"
                  onClick={() => handleSwitchMode('PACKAGE')}
                  className={cn(
                    'rounded-md border px-3.5 py-3 text-left transition-colors',
                    intakeMode === 'PACKAGE'
                      ? 'border-[#0F766E] bg-[#F0FDFA]'
                      : 'border-[#E2E8F0] bg-white hover:bg-slate-50',
                  )}
                >
                  <p className="text-[13.5px] font-semibold text-slate-900">
                    Khám theo gói (Mẫu số 03)
                  </p>
                  <p className="mt-0.5 text-xs text-slate-500">
                    Đi học/Đi làm hoặc Định kỳ — tùy chọn thêm khoa/CLS ngoài gói
                  </p>
                </button>
                <button
                  type="button"
                  onClick={() => handleSwitchMode('ON_DEMAND')}
                  className={cn(
                    'rounded-md border px-3.5 py-3 text-left transition-colors',
                    intakeMode === 'ON_DEMAND'
                      ? 'border-[#0F766E] bg-[#F0FDFA]'
                      : 'border-[#E2E8F0] bg-white hover:bg-slate-50',
                  )}
                >
                  <p className="text-[13.5px] font-semibold text-slate-900">
                    Khám theo yêu cầu (ON_DEMAND)
                  </p>
                  <p className="mt-0.5 text-xs text-slate-500">
                    Không gắn gói, tự chọn lẻ chuyên khoa lá và dịch vụ CLS
                  </p>
                </button>
              </div>

              {intakeMode === 'PACKAGE' ? (
                <div className="space-y-3">
                  <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
                    <Select
                      label="Mục đích khám"
                      value={packagedPurpose}
                      onChange={(e) => handleSwitchPurpose(e.target.value as PackagedPurpose)}
                      options={[
                        { value: 'STUDY_OR_WORK', label: EXAM_PURPOSE_LABELS.STUDY_OR_WORK },
                        { value: 'PERIODIC', label: EXAM_PURPOSE_LABELS.PERIODIC },
                      ]}
                    />

                    <div className="sm:col-span-2">
                      <Select
                        label="Gói khám áp dụng"
                        required
                        value={selectedPackageId}
                        onChange={(e) => handleSelectPackage(e.target.value)}
                        options={[
                          {
                            value: '',
                            label: packagesQuery.isLoading
                              ? 'Đang tải danh sách gói...'
                              : '— Chọn gói khám tương thích —',
                          },
                          ...compatiblePackages.map((pkg) => ({
                            value: pkg.id,
                            label: `${pkg.packageCode} — ${pkg.packageName} (${formatCurrencyVnd(pkg.basePrice)} · ${APPLICABLE_GENDER_LABELS[pkg.applicableGender]})`,
                          })),
                        ]}
                      />
                    </div>
                  </div>

                  {activeSelectedPackage && (
                    <div className="rounded-md border border-[#E2E8F0] bg-[#FAFBFC] p-3 text-xs">
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <span className="font-semibold text-slate-800">
                          Hạng mục trong gói ({visiblePackageItems.length} mục khớp giới tính{' '}
                          {selectedPatient
                            ? PATIENT_GENDER_LABELS[selectedPatient.gender]
                            : 'mặc định'}
                          )
                        </span>
                        <span className="font-mono font-semibold text-[#0F766E] tabular-nums">
                          {formatCurrencyVnd(activeSelectedPackage.basePrice)}
                        </span>
                      </div>
                      <p className="mt-1 leading-relaxed text-slate-600">
                        {visiblePackageItems.map((i) => i.itemName ?? i.itemCode).join(' · ')}
                      </p>
                    </div>
                  )}
                </div>
              ) : (
                <label className="flex items-center gap-2.5 rounded-md border border-[#E2E8F0] bg-[#FAFBFC] px-3.5 py-2.5 text-xs font-medium text-slate-800">
                  <input
                    type="checkbox"
                    checked={requiresVitals}
                    onChange={(e) => setRequiresVitals(e.target.checked)}
                    className="h-4 w-4 rounded-sm border-slate-300 text-[#0F766E] focus:ring-[#0F766E]"
                  />
                  <span>
                    Yêu cầu đo sinh hiệu (<code>requiresVitals</code>) — bật nếu cần Điều dưỡng đo
                    chiều cao, cân nặng, mạch, huyết áp trước kết luận
                  </span>
                </label>
              )}

              {/* Extra Leaf Specialties & CLS picker */}
              <div className="grid grid-cols-1 gap-3.5 border-t border-slate-100 pt-3.5 md:grid-cols-2">
                <div className="space-y-2">
                  <div className="flex items-center justify-between">
                    <h4 className="text-xs font-semibold text-slate-800">
                      {intakeMode === 'ON_DEMAND'
                        ? 'Chuyên khoa lá chọn khám'
                        : 'Chuyên khoa lá chọn thêm (ngoài gói)'}
                    </h4>
                    <span className="font-mono text-[11px] text-slate-500 tabular-nums">
                      Đã chọn: {selectedExtraSpecialties.length}
                    </span>
                  </div>
                  <div className="max-h-60 divide-y divide-slate-100 overflow-y-auto rounded-md border border-[#E2E8F0] bg-white">
                    {availableExtraSpecialties.length === 0 ? (
                      <p className="px-3 py-3 text-xs text-slate-500">
                        Tất cả chuyên khoa lá phù hợp đã có trong gói khám.
                      </p>
                    ) : (
                      availableExtraSpecialties.map((spec) => {
                        const checked = extraSpecialtyIds.includes(spec.id)
                        return (
                          <label
                            key={spec.id}
                            className={cn(
                              'flex cursor-pointer items-center justify-between gap-2 px-3 py-2 text-[12.5px] transition-colors',
                              checked ? 'bg-[#F0FDFA]' : 'hover:bg-slate-50',
                            )}
                          >
                            <div className="flex min-w-0 items-center gap-2">
                              <input
                                type="checkbox"
                                checked={checked}
                                onChange={() => toggleExtraSpecialty(spec.id)}
                                className="h-3.5 w-3.5 shrink-0 rounded-sm border-slate-300 text-[#0F766E] focus:ring-[#0F766E]"
                              />
                              <div className="min-w-0">
                                <p className="truncate font-medium text-slate-800">{spec.name}</p>
                                <p className="font-mono text-[10.5px] text-slate-400">
                                  {spec.code}
                                </p>
                              </div>
                            </div>
                            <span className="shrink-0 font-mono text-[11.5px] text-slate-700 tabular-nums">
                              {formatCurrencyVnd(spec.defaultPrice)}
                            </span>
                          </label>
                        )
                      })
                    )}
                  </div>
                </div>

                <div className="space-y-2">
                  <div className="flex items-center justify-between">
                    <h4 className="text-xs font-semibold text-slate-800">
                      {intakeMode === 'ON_DEMAND'
                        ? 'Dịch vụ CLS chọn khám'
                        : 'Dịch vụ CLS chọn thêm (ngoài gói)'}
                    </h4>
                    <span className="font-mono text-[11px] text-slate-500 tabular-nums">
                      Đã chọn: {selectedExtraDiagnostics.length}
                    </span>
                  </div>
                  <div className="max-h-60 divide-y divide-slate-100 overflow-y-auto rounded-md border border-[#E2E8F0] bg-white">
                    {availableExtraDiagnostics.length === 0 ? (
                      <p className="px-3 py-3 text-xs text-slate-500">
                        Tất cả dịch vụ CLS đang mở đã có trong gói khám.
                      </p>
                    ) : (
                      availableExtraDiagnostics.map((diag) => {
                        const checked = extraDiagnosticIds.includes(diag.id)
                        return (
                          <label
                            key={diag.id}
                            className={cn(
                              'flex cursor-pointer items-center justify-between gap-2 px-3 py-2 text-[12.5px] transition-colors',
                              checked ? 'bg-[#F0FDFA]' : 'hover:bg-slate-50',
                            )}
                          >
                            <div className="flex min-w-0 items-center gap-2">
                              <input
                                type="checkbox"
                                checked={checked}
                                onChange={() => toggleExtraDiagnostic(diag.id)}
                                className="h-3.5 w-3.5 shrink-0 rounded-sm border-slate-300 text-[#0F766E] focus:ring-[#0F766E]"
                              />
                              <div className="min-w-0">
                                <p className="truncate font-medium text-slate-800">
                                  {diag.serviceName}
                                </p>
                                <p className="truncate text-[10.5px] text-slate-400">
                                  <span className="font-mono">{diag.serviceCode}</span> ·{' '}
                                  {DIAGNOSTIC_CATEGORY_LABELS[diag.category]}
                                </p>
                              </div>
                            </div>
                            <span className="shrink-0 font-mono text-[11.5px] text-slate-700 tabular-nums">
                              {formatCurrencyVnd(diag.defaultPrice)}
                            </span>
                          </label>
                        )
                      })
                    )}
                  </div>
                </div>
              </div>

              {/* Administrative Metadata */}
              <div className="grid grid-cols-1 gap-3 border-t border-slate-100 pt-3.5 sm:grid-cols-3">
                <Input
                  label="Phân loại đối tượng"
                  placeholder="VD: Người xin việc làm"
                  value={subjectCategory}
                  onChange={(e) => setSubjectCategory(e.target.value)}
                />
                <Input
                  label="Nguồn chi trả"
                  placeholder="Tự chi trả"
                  value={paymentSource}
                  onChange={(e) => setPaymentSource(e.target.value)}
                />
                <Input
                  label="Lý do khám"
                  placeholder="VD: Khám tuyển dụng"
                  value={examReason}
                  onChange={(e) => setExamReason(e.target.value)}
                />
              </div>
            </CardContent>
          </Card>

          {/* Block 3: 22-question Medical History */}
          <Card>
            <CardHeader>
              <div>
                <CardTitle>Bước 3 · Khai Tiền sử bệnh (Mẫu số 03)</CardTitle>
                <CardDescription>
                  Mặc định tất cả câu hỏi là &ldquo;Không&rdquo;. Nhấn &ldquo;Có&rdquo; để mở ô ghi
                  rõ chi tiết ngay bên dưới.
                </CardDescription>
              </div>
            </CardHeader>
            <CardContent>
              <MedicalHistoryForm
                value={medicalHistory}
                onChange={setMedicalHistory}
                patientGender={patientGender}
              />
            </CardContent>
          </Card>
        </div>

        {/* Right Sticky Summary Column (4 cols) */}
        <div className="lg:col-span-4">
          <div className="sticky top-[68px] space-y-3">
            <Card>
              <CardHeader>
                <div>
                  <CardTitle>Tóm tắt Tiếp nhận &amp; Tạm tính</CardTitle>
                  <CardDescription>Chi phí sẽ được chốt cứng vào snapshot hồ sơ</CardDescription>
                </div>
              </CardHeader>
              <CardContent className="space-y-3.5">
                <dl className="divide-y divide-slate-100 text-[13px]">
                  <div className="flex items-center justify-between gap-2 pb-2">
                    <dt className="text-slate-500">Bệnh nhân</dt>
                    <dd className="truncate font-semibold text-slate-900">
                      {selectedPatient ? selectedPatient.fullName : 'Chưa chọn'}
                    </dd>
                  </div>
                  <div className="flex items-center justify-between gap-2 py-2">
                    <dt className="text-slate-500">Giới tính / Độ tuổi</dt>
                    <dd className="font-mono text-xs text-slate-700 tabular-nums">
                      {selectedPatient
                        ? `${PATIENT_GENDER_LABELS[selectedPatient.gender]} · ${patientAge ?? '—'} tuổi`
                        : '—'}
                    </dd>
                  </div>
                  <div className="flex items-center justify-between gap-2 py-2">
                    <dt className="text-slate-500">Hình thức</dt>
                    <dd className="text-xs font-medium text-slate-800">
                      {intakeMode === 'ON_DEMAND'
                        ? 'Khám theo yêu cầu (ON_DEMAND)'
                        : EXAM_PURPOSE_LABELS[packagedPurpose]}
                    </dd>
                  </div>
                  <div className="flex items-center justify-between gap-2 py-2">
                    <dt className="text-slate-500">Đo sinh hiệu</dt>
                    <dd className="text-xs font-medium text-slate-800">
                      {requiresVitals ? 'Bắt buộc' : 'Không bắt buộc'}
                    </dd>
                  </div>
                </dl>

                <div className="divide-y divide-slate-200 rounded-md border border-[#E2E8F0] bg-[#FAFBFC] text-[12.5px]">
                  <div className="flex items-center justify-between px-3 py-2">
                    <span className="text-slate-600">
                      Giá gói khám{activeSelectedPackage ? ` (${activeSelectedPackage.packageCode})` : ''}
                    </span>
                    <span className="font-mono font-medium text-slate-900 tabular-nums">
                      {formatCurrencyVnd(packagePrice)}
                    </span>
                  </div>
                  <div className="flex items-center justify-between px-3 py-2">
                    <span className="text-slate-600">
                      Chuyên khoa chọn thêm ({selectedExtraSpecialties.length})
                    </span>
                    <span className="font-mono font-medium text-slate-900 tabular-nums">
                      {formatCurrencyVnd(extraStationsPrice)}
                    </span>
                  </div>
                  <div className="flex items-center justify-between px-3 py-2">
                    <span className="text-slate-600">
                      Dịch vụ CLS chọn thêm ({selectedExtraDiagnostics.length})
                    </span>
                    <span className="font-mono font-medium text-slate-900 tabular-nums">
                      {formatCurrencyVnd(extraDiagnosticsPrice)}
                    </span>
                  </div>
                  <div className="flex items-baseline justify-between bg-white px-3 py-2.5">
                    <span className="font-semibold text-slate-900">Tổng tạm tính</span>
                    <span className="font-mono text-[16px] font-bold text-[#0F766E] tabular-nums">
                      {formatCurrencyVnd(totalEstimatedPrice)}
                    </span>
                  </div>
                </div>

                <label className="flex items-start gap-2 rounded-md border border-[#E2E8F0] bg-white px-3 py-2.5 text-xs text-slate-700">
                  <input
                    type="checkbox"
                    checked={consentAccepted}
                    onChange={(e) => setConsentAccepted(e.target.checked)}
                    className="mt-0.5 h-4 w-4 shrink-0 rounded-sm border-slate-300 text-[#0F766E] focus:ring-[#0F766E]"
                  />
                  <span>
                    Người khám xác nhận đồng ý thực hiện quy trình khám sức khỏe và cam kết thông
                    tin khai báo tiền sử là chính xác.
                  </span>
                </label>

                <Alert variant="info">
                  Sau khi tạo, hồ sơ chuyển sang quầy <strong>Xác nhận thanh toán đầu vào</strong>{' '}
                  để thu ngân xác nhận và mở khóa khám.
                </Alert>

                <Button
                  variant="primary"
                  size="lg"
                  className="w-full"
                  isLoading={registerMutation.isPending}
                  leftIcon={<Check className="h-4 w-4" />}
                  onClick={() => void handleSubmitIntake()}
                >
                  Tạo hồ sơ tiếp nhận
                </Button>
              </CardContent>
            </Card>
          </div>
        </div>
      </div>

      <PatientFormModal
        isOpen={isPatientModalOpen}
        onClose={() => setIsPatientModalOpen(false)}
        editingPatient={editingPatient}
        initialSearchText={lookupInput}
        onSaved={(saved) => handleSelectPatient(saved)}
      />
    </div>
  )
}
