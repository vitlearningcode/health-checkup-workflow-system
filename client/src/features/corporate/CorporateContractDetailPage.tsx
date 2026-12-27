import {
  ArrowLeft,
  CheckCircle2,
  Download,
  Edit2,
  FileSpreadsheet,
  Search,
  Upload,
  XCircle,
} from 'lucide-react'
import { useMemo, useRef, useState, type DragEvent } from 'react'
import { Link, useParams } from 'react-router-dom'
import { extractApiErrorMessage, parseProblemDetails } from '../../shared/api/problemDetails'
import {
  Alert,
  Badge,
  Button,
  Card,
  CardContent,
  CardDescription,
  CardFooter,
  CardHeader,
  CardTitle,
  ConfirmDialog,
  EmptyTableState,
  Input,
  PageLoader,
  Select,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
  useToast,
} from '../../shared/components/ui'
import {
  BATCH_IMPORT_JOB_STATUS_LABELS,
  BATCH_IMPORT_ROW_STATUS_LABELS,
  CORPORATE_CONTRACT_STATUS_LABELS,
  EXAM_CASE_STATUS_LABELS,
  PATIENT_GENDER_LABELS,
  getBatchJobStatusBadgeVariant,
  getBatchRowStatusBadgeVariant,
  getCorporateContractStatusBadgeVariant,
  getExamCaseStatusBadgeVariant,
  type BatchImportRowStatus,
} from '../../shared/constants/domain'
import { cn } from '../../shared/utils/cn'
import { formatCurrencyVnd, formatDate, formatDateTime } from '../../shared/utils/format'
import { useDebouncedValue } from '../../shared/utils/useDebouncedValue'
import axios from 'axios'
import {
  downloadCorporateBatchErrorReportApi,
  downloadCorporateImportTemplateApi,
  downloadCorporateSummaryReportApi,
} from './api'
import { CorporateCheckInDrawer } from './components/CorporateCheckInDrawer'
import { CorporateContractFormModal } from './components/CorporateContractFormModal'
import {
  useBatchImportJobQuery,
  useCancelBatchImportMutation,
  useCommitBatchImportMutation,
  useCorporateCheckInQueueQuery,
  useCorporateContractDetailQuery,
  useValidateBatchImportMutation,
} from './hooks'
import {
  getBatchSessionStorageKey,
  parseBatchRowRawPayload,
  parseBatchRowValidationErrors,
} from './schemas'
import type { CorporateCheckInQueueItemDto } from './types'

type DetailTab = 'import' | 'checkin'
type RowFilter = 'ALL' | 'VALID' | 'INVALID' | 'SKIPPED_DUPLICATE' | 'IMPORTED'

export function CorporateContractDetailPage() {
  const { id } = useParams<{ id: string }>()
  const toast = useToast()
  const fileInputRef = useRef<HTMLInputElement | null>(null)

  const [activeTab, setActiveTab] = useState<DetailTab>('import')
  const [isEditOpen, setIsEditOpen] = useState(false)

  // Batch import state
  const [activeBatchId, setActiveBatchId] = useState<string | undefined>(() => {
    if (!id) {
      return undefined
    }
    try {
      return window.sessionStorage.getItem(getBatchSessionStorageKey(id)) ?? undefined
    } catch {
      return undefined
    }
  })
  const [isDragging, setIsDragging] = useState(false)
  const [uploadError, setUploadError] = useState<{ code?: string; message: string } | null>(null)
  const [rowFilter, setRowFilter] = useState<RowFilter>('ALL')
  const [isCancelBatchOpen, setIsCancelBatchOpen] = useState(false)
  const [isDownloadingTemplate, setIsDownloadingTemplate] = useState(false)
  const [isDownloadingErrorReport, setIsDownloadingErrorReport] = useState(false)
  const [isExportingSummary, setIsExportingSummary] = useState(false)

  // Check-in queue state
  const [checkInSearch, setCheckInSearch] = useState('')
  const debouncedCheckInSearch = useDebouncedValue(checkInSearch, 250)
  const [checkInFilter, setCheckInFilter] = useState<'all' | 'pending' | 'checked_in'>('all')
  const [selectedCheckInItem, setSelectedCheckInItem] =
    useState<CorporateCheckInQueueItemDto | null>(null)

  const contractQuery = useCorporateContractDetailQuery(id)
  const batchQuery = useBatchImportJobQuery(activeBatchId)
  const validateMutation = useValidateBatchImportMutation(id ?? '')
  const cancelBatchMutation = useCancelBatchImportMutation()
  const commitBatchMutation = useCommitBatchImportMutation(id ?? '')

  const checkInQueueAllQuery = useCorporateCheckInQueueQuery(id)
  const checkInQueueQuery = useCorporateCheckInQueueQuery(id, {
    search: debouncedCheckInSearch.trim() || undefined,
    checkedIn:
      checkInFilter === 'pending' ? false : checkInFilter === 'checked_in' ? true : undefined,
  })

  const contract = contractQuery.data
  const batchJob = batchQuery.data

  const queueStats = useMemo(() => {
    const all = checkInQueueAllQuery.data ?? []
    const checkedInCount = all.filter((i) => i.status !== 'REGISTERED').length
    return {
      totalCreated: all.length,
      checkedInCount,
      waitingCount: all.length - checkedInCount,
    }
  }, [checkInQueueAllQuery.data])

  const filteredBatchRows = useMemo(() => {
    const rows = batchJob?.rows ?? []
    if (rowFilter === 'ALL') {
      return rows
    }
    return rows.filter((r) => r.status === (rowFilter as BatchImportRowStatus))
  }, [batchJob?.rows, rowFilter])

  const persistBatchId = (batchId: string | undefined) => {
    setActiveBatchId(batchId)
    if (!id) {
      return
    }
    try {
      const key = getBatchSessionStorageKey(id)
      if (batchId) {
        window.sessionStorage.setItem(key, batchId)
      } else {
        window.sessionStorage.removeItem(key)
      }
    } catch {
      // Ignore storage quota / privacy mode errors
    }
  }

  const handleDownloadTemplate = async () => {
    setIsDownloadingTemplate(true)
    try {
      await downloadCorporateImportTemplateApi()
      toast.success('Đã tải xuống file Excel mẫu chuẩn.')
    } catch (err: unknown) {
      toast.error(extractApiErrorMessage(err, 'Không thể tải file Excel mẫu.'))
    } finally {
      setIsDownloadingTemplate(false)
    }
  }

  const handleUploadFile = async (file: File) => {
    setUploadError(null)
    if (!file.name.toLowerCase().endsWith('.xlsx')) {
      setUploadError({
        code: 'BatchImport.InvalidExtension',
        message: 'Chỉ chấp nhận tệp định dạng Excel (.xlsx).',
      })
      return
    }

    try {
      const job = await validateMutation.mutateAsync(file)
      persistBatchId(job.id)
      setRowFilter('ALL')
      toast.success(
        `Đã kiểm tra ${job.totalRows} dòng: ${job.validRows} hợp lệ, ${job.invalidRows} lỗi, ${job.skippedRows} trùng lặp.`,
      )
    } catch (err: unknown) {
      let code: string | undefined
      if (axios.isAxiosError(err) && err.response) {
        const problem = parseProblemDetails(err.response.data)
        code = problem?.code
      }
      setUploadError({
        code,
        message: extractApiErrorMessage(err, 'Không thể kiểm tra tệp Excel tải lên.'),
      })
    } finally {
      if (fileInputRef.current) {
        fileInputRef.current.value = ''
      }
    }
  }

  const handleDrop = (e: DragEvent<HTMLDivElement>) => {
    e.preventDefault()
    setIsDragging(false)
    const file = e.dataTransfer.files?.[0]
    if (file) {
      void handleUploadFile(file)
    }
  }

  const handleDownloadErrorReport = async () => {
    if (!batchJob || !contract) {
      return
    }
    setIsDownloadingErrorReport(true)
    try {
      await downloadCorporateBatchErrorReportApi(batchJob.id, contract.contractCode)
      toast.success('Đã tải xuống báo cáo các dòng lỗi / trùng lặp (.xlsx).')
    } catch (err: unknown) {
      toast.error(extractApiErrorMessage(err, 'Không thể xuất báo cáo dòng lỗi.'))
    } finally {
      setIsDownloadingErrorReport(false)
    }
  }

  const handleExportSummaryReport = async () => {
    if (!contract) {
      return
    }
    setIsExportingSummary(true)
    try {
      await downloadCorporateSummaryReportApi(contract.id, contract.contractCode)
      toast.success(`Đã xuất báo cáo tổng hợp khám đoàn ${contract.contractCode}.`)
    } catch (err: unknown) {
      toast.error(extractApiErrorMessage(err, 'Không thể xuất báo cáo tổng hợp đoàn.'))
    } finally {
      setIsExportingSummary(false)
    }
  }

  const handleConfirmCancelBatch = async () => {
    if (!batchJob) {
      return
    }
    try {
      await cancelBatchMutation.mutateAsync({
        batchId: batchJob.id,
        reason: 'Hủy lô kiểm tra để HR cập nhật và tải lại tệp Excel mới',
      })
      toast.success(
        'Đã hủy lô kiểm tra. Hiện có thể tải lại tệp Excel (kể cả tệp trùng SHA-256 trước đó).',
      )
      setIsCancelBatchOpen(false)
    } catch (err: unknown) {
      toast.error(extractApiErrorMessage(err, 'Không thể hủy lô kiểm tra.'))
    }
  }

  const handleCommitBatch = async () => {
    if (!batchJob) {
      return
    }
    try {
      const committed = await commitBatchMutation.mutateAsync(batchJob.id)
      toast.success(
        `Đã xác nhận nhập thành công ${committed.importedRows} hồ sơ công nợ đoàn (chờ tiếp đón).`,
      )
      setActiveTab('checkin')
    } catch (err: unknown) {
      toast.error(extractApiErrorMessage(err, 'Không thể xác nhận Commit lô import.'))
    }
  }

  if (contractQuery.isLoading) {
    return <PageLoader message="Đang tải chi tiết hợp đồng khám đoàn..." />
  }

  if (contractQuery.isError || !contract) {
    return (
      <div className="space-y-3">
        <Link
          to="/corporate-contracts"
          className="inline-flex items-center gap-1 text-xs font-medium text-slate-500 hover:text-[#0F766E]"
        >
          <ArrowLeft className="h-3.5 w-3.5" />
          Quay lại Danh sách hợp đồng
        </Link>
        <Alert variant="error" title="Không tìm thấy hợp đồng khám đoàn">
          {extractApiErrorMessage(contractQuery.error)}
        </Alert>
      </div>
    )
  }

  const checkInQueue = checkInQueueQuery.data ?? []

  return (
    <div className="space-y-4">
      {/* Header */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <Link
            to="/corporate-contracts"
            className="inline-flex items-center gap-1 text-xs font-medium text-slate-500 transition-colors hover:text-[#0F766E]"
          >
            <ArrowLeft className="h-3.5 w-3.5" />
            Quay lại Danh sách hợp đồng
          </Link>
          <div className="mt-1 flex flex-wrap items-center gap-2.5">
            <h1 className="font-mono text-xl font-bold tracking-tight text-slate-900">
              {contract.contractCode}
            </h1>
            <Badge variant={getCorporateContractStatusBadgeVariant(contract.status)} withDot>
              {CORPORATE_CONTRACT_STATUS_LABELS[contract.status]}
            </Badge>
          </div>
          <p className="mt-0.5 text-xs text-slate-600">
            <strong>{contract.companyName}</strong> · MST:{' '}
            <span className="font-mono">{contract.taxCode}</span> · Liên hệ:{' '}
            {contract.contactPerson} (<span className="font-mono">{contract.contactPhone}</span>)
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <Button
            variant="outline"
            size="sm"
            isLoading={isExportingSummary}
            leftIcon={<FileSpreadsheet className="h-3.5 w-3.5" />}
            onClick={() => void handleExportSummaryReport()}
          >
            Xuất báo cáo tổng hợp (.xlsx)
          </Button>
          <Button
            variant="outline"
            size="sm"
            leftIcon={<Edit2 className="h-3.5 w-3.5" />}
            onClick={() => setIsEditOpen(true)}
          >
            Sửa hợp đồng
          </Button>
        </div>
      </div>

      {/* Unified 4-cell Summary Strip */}
      <div className="grid grid-cols-1 divide-y divide-slate-200 rounded-md border border-[#E2E8F0] bg-white sm:grid-cols-2 sm:divide-y-0 lg:grid-cols-4 lg:divide-x">
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Gói mặc định Nam / Nữ</p>
          <p className="mt-1 truncate font-mono text-[12.5px] font-semibold text-slate-900">
            {contract.defaultPackageMaleCode} / {contract.defaultPackageFemaleCode}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Thời hạn hiệu lực</p>
          <p className="mt-1 font-mono text-[13px] font-semibold text-slate-900 tabular-nums">
            {formatDate(contract.startDate)} → {formatDate(contract.endDate)}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Hồ sơ đã tạo / Dự kiến</p>
          <p className="mt-1 font-mono text-[15px] font-semibold text-[#0F766E] tabular-nums">
            {queueStats.totalCreated} / {contract.expectedHeadcount}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Đã Check-in / Chờ Check-in</p>
          <p className="mt-1 font-mono text-[15px] font-semibold text-slate-900 tabular-nums">
            {queueStats.checkedInCount}{' '}
            <span className="text-xs font-normal text-slate-400">/ {queueStats.waitingCount} chờ</span>
          </p>
        </div>
      </div>

      {/* Operational Tabs */}
      <div className="flex items-center gap-1 border-b border-[#E2E8F0]">
        <button
          type="button"
          onClick={() => setActiveTab('import')}
          className={cn(
            'relative -mb-px border-b-2 px-4 py-2 text-[13px] font-medium transition-colors',
            activeTab === 'import'
              ? 'border-[#0F766E] font-semibold text-[#0F766E]'
              : 'border-transparent text-slate-600 hover:text-slate-900',
          )}
        >
          Import Danh sách Excel
        </button>
        <button
          type="button"
          onClick={() => setActiveTab('checkin')}
          className={cn(
            'relative -mb-px border-b-2 px-4 py-2 text-[13px] font-medium transition-colors',
            activeTab === 'checkin'
              ? 'border-[#0F766E] font-semibold text-[#0F766E]'
              : 'border-transparent text-slate-600 hover:text-slate-900',
          )}
        >
          Quầy Check-in Ngày khám
          <span className="ml-1.5 font-mono text-[11.5px] text-slate-500 tabular-nums">
            ({queueStats.waitingCount} chờ)
          </span>
        </button>
      </div>

      {activeTab === 'import' ? (
        <div className="space-y-4">
          {/* Upload Pipeline Card */}
          <Card>
            <CardHeader>
              <div>
                <CardTitle>Tải lên &amp; Kiểm tra Danh sách Nhân sự</CardTitle>
                <CardDescription>
                  Hệ thống tự kiểm tra mã băm SHA-256 chống tải trùng, chuẩn CCCD 12 số, độ tuổi và
                  giới tính trước khi cho phép Commit.
                </CardDescription>
              </div>
              <Button
                variant="outline"
                size="sm"
                isLoading={isDownloadingTemplate}
                leftIcon={<Download className="h-3.5 w-3.5" />}
                onClick={() => void handleDownloadTemplate()}
              >
                Tải file Excel mẫu (.xlsx)
              </Button>
            </CardHeader>
            <CardContent className="space-y-3.5">
              {uploadError && (
                <Alert
                  variant="error"
                  title={
                    uploadError.code === 'BatchImport.DuplicateFileHash'
                      ? 'Phát hiện tệp Excel trùng lặp (SHA-256)'
                      : 'Tải lên / Kiểm tra tệp thất bại'
                  }
                >
                  {uploadError.message}
                  {uploadError.code && (
                    <span className="mt-1 block font-mono text-[11px] opacity-80">
                      Mã lỗi: {uploadError.code}
                    </span>
                  )}
                </Alert>
              )}

              <div
                onDragOver={(e) => {
                  e.preventDefault()
                  setIsDragging(true)
                }}
                onDragLeave={() => setIsDragging(false)}
                onDrop={handleDrop}
                className={cn(
                  'flex flex-col items-center justify-center rounded-md border border-dashed px-6 py-7 text-center transition-colors',
                  isDragging
                    ? 'border-[#0F766E] bg-[#F0FDFA]'
                    : 'border-slate-300 bg-[#FAFBFC] hover:border-slate-400',
                )}
              >
                <FileSpreadsheet className="h-7 w-7 text-[#0F766E]" />
                <p className="mt-2 text-[13.5px] font-semibold text-slate-900">
                  Kéo thả tệp Excel (.xlsx) vào đây hoặc chọn từ máy tính
                </p>
                <p className="mt-1 text-xs text-slate-500">
                  Dữ liệu bắt đầu từ dòng 2 · Tự động ánh xạ gói Nam (
                  <span className="font-mono">{contract.defaultPackageMaleCode}</span>) và gói Nữ (
                  <span className="font-mono">{contract.defaultPackageFemaleCode}</span>)
                </p>

                <input
                  ref={fileInputRef}
                  type="file"
                  accept=".xlsx,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
                  className="hidden"
                  onChange={(e) => {
                    const file = e.target.files?.[0]
                    if (file) {
                      void handleUploadFile(file)
                    }
                  }}
                />
                <Button
                  variant="primary"
                  size="sm"
                  className="mt-3.5"
                  isLoading={validateMutation.isPending}
                  leftIcon={<Upload className="h-3.5 w-3.5" />}
                  onClick={() => fileInputRef.current?.click()}
                >
                  Chọn tệp .xlsx để kiểm tra
                </Button>
              </div>
            </CardContent>
          </Card>

          {/* Batch Job Preview */}
          {batchQuery.isLoading ? (
            <PageLoader message="Đang tải kết quả kiểm tra lô import..." />
          ) : batchJob ? (
            <div className="space-y-3">
              {/* Batch Header & Action Buttons */}
              <div className="flex flex-wrap items-center justify-between gap-3 rounded-md border border-[#E2E8F0] bg-white px-4 py-3">
                <div className="min-w-0 space-y-0.5">
                  <div className="flex flex-wrap items-center gap-2">
                    <span className="truncate font-semibold text-slate-900">
                      {batchJob.fileName}
                    </span>
                    <Badge variant={getBatchJobStatusBadgeVariant(batchJob.status)} withDot>
                      {BATCH_IMPORT_JOB_STATUS_LABELS[batchJob.status]}
                    </Badge>
                  </div>
                  <p className="font-mono text-[11px] text-slate-500 tabular-nums">
                    SHA-256: {batchJob.fileHashSha256.slice(0, 16)}… · Tải lúc{' '}
                    {formatDateTime(batchJob.createdAt)}
                  </p>
                </div>

                <div className="flex flex-wrap items-center gap-2">
                  {batchJob.invalidRows + batchJob.skippedRows > 0 && (
                    <Button
                      variant="outline"
                      size="xs"
                      isLoading={isDownloadingErrorReport}
                      leftIcon={<Download className="h-3.5 w-3.5" />}
                      onClick={() => void handleDownloadErrorReport()}
                    >
                      Tải báo cáo dòng lỗi (.xlsx)
                    </Button>
                  )}

                  {batchJob.status === 'VALIDATED' && (
                    <>
                      <Button
                        variant="outline"
                        size="xs"
                        leftIcon={<XCircle className="h-3.5 w-3.5" />}
                        onClick={() => setIsCancelBatchOpen(true)}
                      >
                        Hủy lô kiểm tra
                      </Button>
                      <Button
                        variant="primary"
                        size="xs"
                        disabled={batchJob.validRows === 0}
                        isLoading={commitBatchMutation.isPending}
                        leftIcon={<CheckCircle2 className="h-3.5 w-3.5" />}
                        onClick={() => void handleCommitBatch()}
                      >
                        Xác nhận Import ({batchJob.validRows} dòng)
                      </Button>
                    </>
                  )}
                </div>
              </div>

              {/* 5-cell Counter Strip */}
              <div className="grid grid-cols-2 divide-y divide-slate-200 rounded-md border border-[#E2E8F0] bg-white sm:grid-cols-5 sm:divide-x sm:divide-y-0">
                <div className="px-4 py-2.5">
                  <p className="text-[11.5px] text-slate-500">Tổng dòng</p>
                  <p className="mt-0.5 font-mono text-[15px] font-semibold text-slate-900 tabular-nums">
                    {batchJob.totalRows}
                  </p>
                </div>
                <div className="px-4 py-2.5">
                  <p className="text-[11.5px] text-slate-500">Hợp lệ</p>
                  <p className="mt-0.5 font-mono text-[15px] font-semibold text-emerald-700 tabular-nums">
                    {batchJob.validRows}
                  </p>
                </div>
                <div className="px-4 py-2.5">
                  <p className="text-[11.5px] text-slate-500">Lỗi dữ liệu</p>
                  <p className="mt-0.5 font-mono text-[15px] font-semibold text-red-700 tabular-nums">
                    {batchJob.invalidRows}
                  </p>
                </div>
                <div className="px-4 py-2.5">
                  <p className="text-[11.5px] text-slate-500">Trùng lặp</p>
                  <p className="mt-0.5 font-mono text-[15px] font-semibold text-amber-700 tabular-nums">
                    {batchJob.skippedRows}
                  </p>
                </div>
                <div className="px-4 py-2.5">
                  <p className="text-[11.5px] text-slate-500">Đã tạo hồ sơ</p>
                  <p className="mt-0.5 font-mono text-[15px] font-semibold text-[#0F766E] tabular-nums">
                    {batchJob.importedRows}
                  </p>
                </div>
              </div>

              {/* Filter Chips & Preview Table */}
              <Card>
                <div className="flex flex-wrap items-center justify-between gap-2 border-b border-[#E2E8F0] px-4 py-2.5">
                  <div className="flex flex-wrap items-center gap-1.5">
                    {(
                      [
                        { key: 'ALL', label: `Tất cả (${batchJob.rows.length})` },
                        {
                          key: 'VALID',
                          label: `Hợp lệ (${batchJob.rows.filter((r) => r.status === 'VALID').length})`,
                        },
                        {
                          key: 'INVALID',
                          label: `Lỗi (${batchJob.rows.filter((r) => r.status === 'INVALID').length})`,
                        },
                        {
                          key: 'SKIPPED_DUPLICATE',
                          label: `Trùng lặp (${batchJob.rows.filter((r) => r.status === 'SKIPPED_DUPLICATE').length})`,
                        },
                        {
                          key: 'IMPORTED',
                          label: `Đã tạo (${batchJob.rows.filter((r) => r.status === 'IMPORTED').length})`,
                        },
                      ] as const
                    ).map((opt) => (
                      <button
                        key={opt.key}
                        type="button"
                        onClick={() => setRowFilter(opt.key)}
                        className={cn(
                          'rounded-md border px-2.5 py-1 text-xs font-medium transition-colors',
                          rowFilter === opt.key
                            ? 'border-[#0F766E] bg-[#F0FDFA] text-[#0F766E]'
                            : 'border-[#E2E8F0] bg-white text-slate-600 hover:bg-slate-50',
                        )}
                      >
                        {opt.label}
                      </button>
                    ))}
                  </div>
                </div>

                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead className="w-14">Dòng</TableHead>
                      <TableHead>Họ tên / CCCD</TableHead>
                      <TableHead>Ngày sinh / Giới tính</TableHead>
                      <TableHead>Địa chỉ (2 cấp)</TableHead>
                      <TableHead>Trạng thái</TableHead>
                      <TableHead>Chi tiết kiểm tra</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {filteredBatchRows.length === 0 ? (
                      <EmptyTableState
                        colSpan={6}
                        title="Không có dòng nào thuộc bộ lọc này"
                        description="Chuyển bộ lọc về Tất cả để xem toàn bộ kết quả."
                      />
                    ) : (
                      filteredBatchRows.map((row) => {
                        const raw = parseBatchRowRawPayload(row.rawPayloadJson)
                        const errs = parseBatchRowValidationErrors(row.validationErrorsJson)
                        return (
                          <TableRow key={row.id}>
                            <TableCell className="font-mono text-xs text-slate-500 tabular-nums">
                              {String(row.rowNumber).padStart(2, '0')}
                            </TableCell>
                            <TableCell>
                              <p className="font-medium text-slate-900">{raw.fullName ?? '—'}</p>
                              <p className="font-mono text-[11.5px] text-slate-500 tabular-nums">
                                {raw.citizenId ?? '—'}
                              </p>
                            </TableCell>
                            <TableCell className="font-mono text-xs whitespace-nowrap text-slate-700 tabular-nums">
                              {raw.dob ? formatDate(raw.dob) : (raw.dateOfBirthRaw ?? '—')}
                              <span className="mx-1.5 text-slate-300">·</span>
                              {raw.gender === 'MALE'
                                ? 'Nam'
                                : raw.gender === 'FEMALE'
                                  ? 'Nữ'
                                  : (raw.genderRaw ?? '—')}
                            </TableCell>
                            <TableCell className="max-w-[200px] truncate text-xs text-slate-600">
                              {[raw.currentWard, raw.currentProvince].filter(Boolean).join(', ') ||
                                '—'}
                            </TableCell>
                            <TableCell>
                              <Badge variant={getBatchRowStatusBadgeVariant(row.status)} withDot>
                                {BATCH_IMPORT_ROW_STATUS_LABELS[row.status]}
                              </Badge>
                            </TableCell>
                            <TableCell className="max-w-[300px] text-xs">
                              {errs.length > 0 ? (
                                <ul className="space-y-0.5 text-red-700">
                                  {errs.map((e, idx) => (
                                    <li key={`${row.id}-err-${idx}`}>{e.message}</li>
                                  ))}
                                </ul>
                              ) : row.createdExamCaseId ? (
                                <Link
                                  to={`/reception/cases/${row.createdExamCaseId}`}
                                  className="font-medium text-[#0F766E] hover:underline"
                                >
                                  Xem hồ sơ đã tạo
                                </Link>
                              ) : (
                                <span className="text-slate-400">Hợp lệ</span>
                              )}
                            </TableCell>
                          </TableRow>
                        )
                      })
                    )}
                  </TableBody>
                </Table>
                <CardFooter>
                  <span className="tabular-nums">
                    Hiển thị {filteredBatchRows.length} / {batchJob.rows.length} dòng
                  </span>
                  <span className="font-mono text-[11px] text-slate-400">{batchJob.id}</span>
                </CardFooter>
              </Card>
            </div>
          ) : null}
        </div>
      ) : (
        /* Tab 2: Check-in Queue */
        <div className="space-y-3">
          <div className="grid grid-cols-1 gap-2.5 rounded-md border border-[#E2E8F0] bg-white p-3 sm:grid-cols-3">
            <div className="sm:col-span-2">
              <Input
                placeholder="Tìm nhanh theo họ tên, CCCD 12 số hoặc mã hồ sơ..."
                value={checkInSearch}
                onChange={(e) => setCheckInSearch(e.target.value)}
                leftElement={<Search className="h-3.5 w-3.5" />}
              />
            </div>
            <Select
              aria-label="Lọc trạng thái check-in"
              value={checkInFilter}
              onChange={(e) =>
                setCheckInFilter(e.target.value as 'all' | 'pending' | 'checked_in')
              }
              options={[
                { value: 'all', label: 'Tất cả nhân sự đoàn' },
                { value: 'pending', label: 'Chưa tiếp đón' },
                { value: 'checked_in', label: 'Đã tiếp đón (Đang/Đã khám)' },
              ]}
            />
          </div>

          {checkInQueueQuery.isLoading ? (
            <PageLoader message="Đang tải danh sách quầy Check-in..." />
          ) : checkInQueueQuery.isError ? (
            <Alert
              variant="error"
              title="Không tải được hàng đợi Check-in"
              action={
                <Button
                  variant="outline"
                  size="xs"
                  onClick={() => void checkInQueueQuery.refetch()}
                >
                  Thử lại
                </Button>
              }
            >
              {extractApiErrorMessage(checkInQueueQuery.error)}
            </Alert>
          ) : (
            <Card>
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>Mã hồ sơ</TableHead>
                    <TableHead>Nhân viên &amp; CCCD</TableHead>
                    <TableHead>Gói khám áp dụng</TableHead>
                    <TableHead className="text-right">Công nợ đoàn</TableHead>
                    <TableHead>Khai tiền sử</TableHead>
                    <TableHead>Trạng thái</TableHead>
                    <TableHead className="text-right">Thao tác</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {checkInQueue.length === 0 ? (
                    <EmptyTableState
                      colSpan={7}
                      title="Chưa có nhân sự trong hàng đợi Check-in"
                      description="Hãy tải lên và Commit danh sách Excel ở tab Import Danh sách Excel."
                    />
                  ) : (
                    checkInQueue.map((item) => {
                      const isPendingCheckIn = item.status === 'REGISTERED'
                      return (
                        <TableRow key={item.examCaseId}>
                          <TableCell className="font-mono text-[12px] font-semibold whitespace-nowrap text-slate-900">
                            {item.caseCode}
                          </TableCell>
                          <TableCell>
                            <p className="font-medium text-slate-900">{item.fullName}</p>
                            <p className="font-mono text-[11.5px] text-slate-500 tabular-nums">
                              {item.citizenId}
                              <span className="mx-1.5 text-slate-300">·</span>
                              {PATIENT_GENDER_LABELS[item.gender]}
                              <span className="mx-1.5 text-slate-300">·</span>
                              {formatDate(item.dateOfBirth)}
                            </p>
                          </TableCell>
                          <TableCell className="max-w-[240px] truncate text-xs text-slate-700">
                            {item.servicePackageName ?? '—'}
                          </TableCell>
                          <TableCell className="text-right font-mono text-[12.5px] font-medium whitespace-nowrap text-slate-900 tabular-nums">
                            {formatCurrencyVnd(item.packagePriceSnapshot)}
                          </TableCell>
                          <TableCell className="font-mono text-[11.5px] text-slate-500 tabular-nums">
                            {item.historyDeclaredAt
                              ? formatDateTime(item.historyDeclaredAt)
                              : 'Chưa khai'}
                          </TableCell>
                          <TableCell>
                            <Badge variant={getExamCaseStatusBadgeVariant(item.status)} withDot>
                              {EXAM_CASE_STATUS_LABELS[item.status]}
                            </Badge>
                          </TableCell>
                          <TableCell className="text-right whitespace-nowrap">
                            {isPendingCheckIn ? (
                              <Button
                                variant="primary"
                                size="xs"
                                onClick={() => setSelectedCheckInItem(item)}
                              >
                                Check-in
                              </Button>
                            ) : (
                              <Link
                                to={`/reception/cases/${item.examCaseId}`}
                                className="inline-flex items-center rounded-md border border-[#E2E8F0] bg-white px-2.5 py-1 text-xs font-medium text-slate-700 hover:border-[#0F766E] hover:text-[#0F766E]"
                              >
                                Xem hồ sơ
                              </Link>
                            )}
                          </TableCell>
                        </TableRow>
                      )
                    })
                  )}
                </TableBody>
              </Table>
              <CardFooter>
                <span className="tabular-nums">
                  Hiển thị {checkInQueue.length} nhân sự hợp đồng {contract.contractCode}
                </span>
                <span className="font-mono text-[11px] text-slate-400">
                  CONTRACT_DEBT · /check-in-queue
                </span>
              </CardFooter>
            </Card>
          )}
        </div>
      )}

      <CorporateContractFormModal
        isOpen={isEditOpen}
        onClose={() => setIsEditOpen(false)}
        editingContract={contract}
      />

      <CorporateCheckInDrawer
        contractId={contract.id}
        item={selectedCheckInItem}
        onClose={() => setSelectedCheckInItem(null)}
      />

      <ConfirmDialog
        isOpen={isCancelBatchOpen}
        onClose={() => setIsCancelBatchOpen(false)}
        onConfirm={() => void handleConfirmCancelBatch()}
        title="Hủy lô kiểm tra Excel hiện tại?"
        message="Lô đang ở trạng thái VALIDATED sẽ chuyển sang CANCELLED để HR có thể chỉnh sửa và tải lên lại đúng tệp này mà không bị chặn bởi mã SHA-256."
        confirmText="Xác nhận hủy lô"
        confirmVariant="danger"
        isLoading={cancelBatchMutation.isPending}
      />
    </div>
  )
}
