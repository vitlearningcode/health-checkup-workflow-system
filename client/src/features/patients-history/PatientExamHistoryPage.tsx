import { ArrowLeft, Download, ExternalLink } from 'lucide-react'
import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { useAuth } from '../../app/useAuth'
import { extractApiErrorMessage } from '../../shared/api/problemDetails'
import { ClinicalMetricValue } from '../../shared/components/clinical'
import {
  Alert,
  Badge,
  Button,
  Card,
  CardFooter,
  EmptyTableState,
  PageLoader,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
  useToast,
} from '../../shared/components/ui'
import {
  CONCLUSIONS_ALLOWED_ROLES,
  HEALTH_CLASSIFICATION_LABELS,
  MAU03_PDF_ALLOWED_ROLES,
  PATIENT_GENDER_LABELS,
  formatConclusionVersionLabel,
  formatRuntimeClinicalText,
  getCitizenIdTypeLabel,
  getExamCaseStatusBadgeVariant,
  getExamCaseStatusLabel,
  getExamModeLabel,
  getExamPurposeLabel,
  getHealthClassificationBadgeVariant,
  type HealthClassification,
} from '../../shared/constants/domain'
import { calculateAgeYears, formatDate } from '../../shared/utils/format'
import { downloadMau03Pdf } from '../conclusions/api'
import { usePatientExamHistoryQuery } from '../conclusions/hooks'
import type { PatientExamHistoryItemDto } from '../conclusions/types'
import { usePatientDetailQuery } from '../reception/hooks'
import { formatFullAddress } from '../reception/schemas'

export function PatientExamHistoryPage() {
  const { patientId } = useParams<{ patientId: string }>()
  const { hasAnyRole } = useAuth()
  const toast = useToast()

  const patientQuery = usePatientDetailQuery(patientId)
  const historyQuery = usePatientExamHistoryQuery(patientId)
  const [downloadingCaseId, setDownloadingCaseId] = useState<string | null>(null)

  const canOpenConclusion = hasAnyRole(CONCLUSIONS_ALLOWED_ROLES)
  const canDownloadPdf = hasAnyRole(MAU03_PDF_ALLOWED_ROLES)
  const canOpenCaseDetail = hasAnyRole(['RECEPTIONIST', 'ADMIN'])

  const handleDownloadPdf = async (item: PatientExamHistoryItemDto) => {
    const currentVersion =
      item.conclusionVersions.find((v) => v.isCurrent) ?? item.conclusionVersions[0]
    if (!currentVersion) {
      return
    }

    setDownloadingCaseId(item.examCaseId)
    try {
      await downloadMau03Pdf(item.examCaseId, {
        caseCode: item.caseCode,
        versionId: item.status === 'CONCLUDED_LOCKED' ? undefined : currentVersion.id,
        versionNo: currentVersion.versionNo,
        mode: 'download',
      })
      toast.success(`Đã tải PDF Giấy KSK hồ sơ ${item.caseCode}.`)
    } catch (err: unknown) {
      toast.error(extractApiErrorMessage(err, 'Không thể tải PDF Giấy khám sức khỏe.'))
    } finally {
      setDownloadingCaseId(null)
    }
  }

  if (patientQuery.isLoading || historyQuery.isLoading) {
    return <PageLoader message="Đang tải lịch sử khám sức khỏe bệnh nhân..." />
  }

  if (patientQuery.isError || !patientQuery.data) {
    return (
      <div className="space-y-3">
        <Link
          to="/"
          className="inline-flex items-center gap-1 text-xs font-medium text-slate-500 hover:text-[#0F766E]"
        >
          <ArrowLeft className="h-3.5 w-3.5" />
          Quay lại trang chủ
        </Link>
        <Alert variant="error" title="Không tải được thông tin bệnh nhân">
          {extractApiErrorMessage(patientQuery.error)}
        </Alert>
      </div>
    )
  }

  const patient = patientQuery.data
  const history = historyQuery.data ?? []
  const age = calculateAgeYears(patient.dateOfBirth)

  return (
    <div className="space-y-4">
      {/* Header */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <span className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            LỊCH SỬ KHÁM SỨC KHỎE
          </span>
          <h1 className="mt-1 text-xl font-bold tracking-tight text-slate-900">
            {patient.fullName}
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            {PATIENT_GENDER_LABELS[patient.gender]}
            {age !== null ? ` · ${age} tuổi` : ''} · Sinh ngày{' '}
            <span className="font-mono tabular-nums">{formatDate(patient.dateOfBirth)}</span> ·{' '}
            {getCitizenIdTypeLabel(patient.citizenIdType)}{' '}
            <span className="font-mono text-slate-700 tabular-nums">{patient.citizenId}</span>
          </p>
        </div>
      </div>

      {/* Patient Administrative Summary Strip */}
      <div className="grid grid-cols-1 divide-y divide-slate-200 rounded-md border border-[#E2E8F0] bg-white sm:grid-cols-2 sm:divide-y-0 lg:grid-cols-4 lg:divide-x">
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Số đợt khám ghi nhận</p>
          <p className="mt-1 text-[16px]">
            <ClinicalMetricValue value={history.length} unit="đợt" valueClassName="text-slate-900" />
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Điện thoại</p>
          <p className="mt-1 font-mono text-[13.5px] font-semibold text-slate-900 tabular-nums">
            {patient.phoneNumber || '—'}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Địa chỉ hiện tại</p>
          <p className="mt-1 truncate text-[13px] font-medium text-slate-800">
            {formatFullAddress(
              patient.currentStreetAddress,
              patient.currentWard,
              patient.currentProvince,
            )}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Đơn vị công tác / Nghề nghiệp</p>
          <p className="mt-1 truncate text-[13px] font-medium text-slate-800">
            {patient.workplaceName || patient.occupation || '—'}
          </p>
        </div>
      </div>

      {/* History Table */}
      {historyQuery.isError ? (
        <Alert
          variant="error"
          title="Không tải được lịch sử khám sức khỏe"
          action={
            <Button variant="outline" size="xs" onClick={() => void historyQuery.refetch()}>
              Thử lại
            </Button>
          }
        >
          {extractApiErrorMessage(historyQuery.error)}
        </Alert>
      ) : (
        <Card>
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Ngày khám / Mã hồ sơ</TableHead>
                <TableHead>Mục đích &amp; Gói khám</TableHead>
                <TableHead>Sinh hiệu cơ bản</TableHead>
                <TableHead>Phân loại &amp; Phiên bản</TableHead>
                <TableHead>Bệnh lý / Bất thường</TableHead>
                <TableHead>Trạng thái</TableHead>
                <TableHead className="text-right">Thao tác</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {history.length === 0 ? (
                <EmptyTableState
                  colSpan={7}
                  title="Chưa có đợt khám sức khỏe nào"
                  description="Bệnh nhân chưa có hồ sơ khám sức khỏe được ghi nhận trên hệ thống."
                />
              ) : (
                history.map((item) => {
                  const currentVersion =
                    item.conclusionVersions.find((v) => v.isCurrent) ??
                    item.conclusionVersions[0]
                  const canExportThis = canDownloadPdf && item.conclusionVersionCount > 0
                  const detailLink = canOpenConclusion
                    ? `/conclusions/${item.examCaseId}`
                    : canOpenCaseDetail
                      ? `/reception/cases/${item.examCaseId}`
                      : null

                  return (
                    <TableRow key={item.examCaseId}>
                      <TableCell className="whitespace-nowrap">
                        <p className="font-mono text-[12px] font-semibold text-slate-900 tabular-nums">
                          {formatDate(item.registeredAt)}
                        </p>
                        <p className="font-mono text-[11px] text-slate-500 tabular-nums">
                          {item.caseCode}
                        </p>
                      </TableCell>

                      <TableCell className="max-w-[230px]">
                        <p className="truncate font-medium text-slate-800">
                          {item.servicePackageName ?? getExamPurposeLabel(item.purposeType)}
                        </p>
                        <p className="truncate text-[11.5px] text-slate-500">
                          {getExamModeLabel(item.examMode)}
                          {item.corporateContractCode ? (
                            <>
                              <span className="mx-1.5 text-slate-300">·</span>
                              <span className="font-mono">{item.corporateContractCode}</span>
                            </>
                          ) : null}
                        </p>
                      </TableCell>

                      <TableCell className="whitespace-nowrap">
                        <div className="space-y-0.5 text-xs">
                          <p>
                            <span className="text-slate-500">BMI: </span>
                            <ClinicalMetricValue
                              value={item.bmi !== null ? item.bmi.toFixed(1) : null}
                              unit="kg/m²"
                              valueClassName="text-xs text-slate-800"
                            />
                          </p>
                          <p>
                            <span className="text-slate-500">HA: </span>
                            <ClinicalMetricValue
                              value={
                                item.systolicBp !== null && item.diastolicBp !== null
                                  ? `${item.systolicBp}/${item.diastolicBp}`
                                  : null
                              }
                              unit="mmHg"
                              valueClassName="text-xs text-slate-800"
                            />
                          </p>
                        </div>
                      </TableCell>

                      <TableCell className="whitespace-nowrap">
                        {item.finalClassification &&
                        item.finalClassification >= 1 &&
                        item.finalClassification <= 5 ? (
                          <Badge variant={getHealthClassificationBadgeVariant(item.finalClassification)}>
                            {HEALTH_CLASSIFICATION_LABELS[item.finalClassification as HealthClassification]}
                          </Badge>
                        ) : item.purposeType === 'ON_DEMAND' ? (
                          <span className="text-xs text-slate-500">Không áp dụng</span>
                        ) : (
                          <span className="text-xs text-slate-400">Chưa kết luận</span>
                        )}
                        {item.conclusionVersionCount > 0 && (
                          <p className="mt-0.5 text-[11px] text-slate-500">
                            {formatConclusionVersionLabel(item.conclusionVersionCount)}
                          </p>
                        )}
                      </TableCell>

                      <TableCell className="max-w-[260px] text-xs">
                        {currentVersion?.currentDiseasesSummary ? (
                          <p className="line-clamp-2 text-slate-800">
                            {currentVersion.currentDiseasesSummary}
                          </p>
                        ) : item.abnormalSummaries.length > 0 ? (
                          <p className="line-clamp-2 text-[#BE123C]">
                            {item.abnormalSummaries.map(formatRuntimeClinicalText).join('; ')}
                          </p>
                        ) : (
                          <span className="text-slate-400">Không ghi nhận bất thường</span>
                        )}
                      </TableCell>

                      <TableCell className="whitespace-nowrap">
                        <Badge variant={getExamCaseStatusBadgeVariant(item.status)} withDot>
                          {getExamCaseStatusLabel(item.status)}
                        </Badge>
                      </TableCell>

                      <TableCell className="text-right whitespace-nowrap">
                        <div className="inline-flex items-center gap-1.5">
                          {detailLink && (
                            <Link
                              to={detailLink}
                              className="inline-flex h-7 items-center gap-1 rounded-md border border-[#E2E8F0] bg-white px-2 text-xs font-medium text-slate-700 transition-colors hover:border-[#0F766E] hover:text-[#0F766E]"
                            >
                              <ExternalLink className="h-3 w-3" />
                              Mở
                            </Link>
                          )}
                          {canExportThis && (
                            <Button
                              variant="outline"
                              size="xs"
                              isLoading={downloadingCaseId === item.examCaseId}
                              leftIcon={<Download className="h-3 w-3" />}
                              onClick={() => void handleDownloadPdf(item)}
                            >
                              PDF
                            </Button>
                          )}
                        </div>
                      </TableCell>
                    </TableRow>
                  )
                })
              )}
            </TableBody>
          </Table>
          <CardFooter>
            <span className="tabular-nums">Tổng cộng {history.length} đợt khám</span>
            <span className="text-[11px] text-slate-400">Sắp xếp mới nhất trước</span>
          </CardFooter>
        </Card>
      )}
    </div>
  )
}
