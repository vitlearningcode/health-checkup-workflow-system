export interface DashboardKpiOverviewDto {
  totalCases: number
  registeredCount: number
  inProgressCount: number
  readyForConclusionCount: number
  concludedLockedCount: number
  amendedCount: number
  cancelledCount: number
  completionRatePercent: number
  individualCaseCount: number
  corporateCaseCount: number
  packageRevenueTotal: number
  supplementalStationValue: number
  supplementalDiagnosticValue: number
  gatekeepingPaidRevenue: number
  gatekeepingCashRevenue: number
  gatekeepingBankTransferRevenue: number
  corporateDebtTotal: number
  totalProjectedValue: number
}

export interface ClassificationDistributionItemDto {
  bucket: string
  label: string
  count: number
}

export interface DailyVolumePointDto {
  date: string
  registeredCount: number
  concludedCount: number
}

export interface SpecialtyQueueBottleneckDto {
  specialtyId: string
  specialtyCode: string
  specialtyName: string
  pendingCount: number
  inProgressCount: number
  waitingTotal: number
}

export interface DiagnosticCategoryQueueMetricDto {
  category: string
  pendingCount: number
  resultedCount: number
  abnormalCount: number
}

export interface CorporateContractProgressDto {
  contractId: string
  contractCode: string
  companyName: string
  status: string
  expectedHeadcount: number
  registeredCount: number
  checkedInCount: number
  concludedCount: number
  cancelledCount: number
  progressPercent: number
}

export interface DashboardOverviewDto {
  fromDate: string
  toDate: string
  contractId: string | null
  kpis: DashboardKpiOverviewDto
  classificationDistribution: ClassificationDistributionItemDto[]
  dailyTimeSeries: DailyVolumePointDto[]
  stationBottlenecks: SpecialtyQueueBottleneckDto[]
  diagnosticBottlenecks: DiagnosticCategoryQueueMetricDto[]
  corporateContractsProgress: CorporateContractProgressDto[]
}

export interface DashboardFilterParams {
  fromDate?: string
  toDate?: string
  contractId?: string
}
