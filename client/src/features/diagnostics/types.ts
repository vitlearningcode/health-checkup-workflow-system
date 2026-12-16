import type {
  DiagnosticCategory,
  DiagnosticResultDataType,
} from '../../shared/constants/domain'

export interface DiagnosticServiceDto {
  id: string
  serviceCode: string
  serviceName: string
  category: DiagnosticCategory
  resultDataType: DiagnosticResultDataType
  unit: string | null
  refMinMale: number | null
  refMaxMale: number | null
  refMinFemale: number | null
  refMaxFemale: number | null
  refTextNormal: string | null
  defaultPrice: number
  isActive: boolean
}

export interface ListDiagnosticServicesParams {
  category?: string
  activeOnly?: boolean
  search?: string
}

export interface UpsertDiagnosticServiceRequest {
  serviceCode: string
  serviceName: string
  category: DiagnosticCategory
  resultDataType: DiagnosticResultDataType
  unit: string | null
  refMinMale: number | null
  refMaxMale: number | null
  refMinFemale: number | null
  refMaxFemale: number | null
  refTextNormal: string | null
  defaultPrice: number
  isActive: boolean
}

export interface UpdateDiagnosticServicePriceRequest {
  defaultPrice: number
}
