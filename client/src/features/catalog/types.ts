import type {
  ApplicableGender,
  ClinicalParameterDataType,
  ConclusionMode,
  ExamPurposeType,
  ServicePackageItemType,
  TemplateStatus,
} from '../../shared/constants/domain'

export interface EnumOptionItem {
  code: string
  label: string
}

export interface ClinicalParameterDefDto {
  id: string
  templateVersionId: string
  specialtyId: string
  specialtyCode: string | null
  specialtyName: string | null
  paramCode: string
  paramName: string
  subGroup: string | null
  dataType: ClinicalParameterDataType
  unit: string | null
  enumOptionsJson: string | null
  validMin: number | null
  validMax: number | null
  normalMinMale: number | null
  normalMaxMale: number | null
  normalMinFemale: number | null
  normalMaxFemale: number | null
  isRequired: boolean
  applicableGender: ApplicableGender
  displayOrder: number
}

export interface ExamTemplateSummaryDto {
  id: string
  formCode: string
  versionNo: number
  title: string
  legalBasis: string
  minAgeYears: number
  maxAgeYears: number | null
  conclusionMode: ConclusionMode
  effectiveFrom: string
  effectiveTo: string | null
  status: TemplateStatus
  parameterCount: number
}

export interface ExamTemplateDetailDto {
  id: string
  formCode: string
  versionNo: number
  title: string
  legalBasis: string
  minAgeYears: number
  maxAgeYears: number | null
  conclusionMode: ConclusionMode
  effectiveFrom: string
  effectiveTo: string | null
  status: TemplateStatus
  parameters: ClinicalParameterDefDto[]
}

export interface ListTemplatesParams {
  formCode?: string
  status?: string
}

export interface GetTemplateByIdParams {
  specialtyId?: string
  gender?: string
}

export interface CreateTemplateRequest {
  formCode: string
  versionNo: number | null
  title: string
  legalBasis: string
  minAgeYears: number
  maxAgeYears: number | null
  conclusionMode: ConclusionMode
  effectiveFrom: string
  effectiveTo: string | null
}

export interface ClinicalParameterRequest {
  specialtyId: string
  paramCode: string
  paramName: string
  subGroup: string | null
  dataType: ClinicalParameterDataType
  unit: string | null
  enumOptionsJson: string | null
  validMin: number | null
  validMax: number | null
  normalMinMale: number | null
  normalMaxMale: number | null
  normalMinFemale: number | null
  normalMaxFemale: number | null
  isRequired: boolean
  applicableGender: ApplicableGender
  displayOrder: number
}

export interface ServicePackageItemDto {
  id: string
  servicePackageId: string
  itemType: ServicePackageItemType
  specialtyId: string | null
  diagnosticServiceId: string | null
  itemCode: string | null
  itemName: string | null
  isRequired: boolean
  allowExemption: boolean
  applicableGender: ApplicableGender
  itemPriceSnapshot: number
}

export interface ServicePackageDto {
  id: string
  packageCode: string
  packageName: string
  templateVersionId: string
  templateFormCode: string | null
  templateVersionNo: number | null
  templateTitle: string | null
  purposeType: ExamPurposeType
  applicableGender: ApplicableGender
  basePrice: number
  totalRetailPrice: number
  isActive: boolean
  items: ServicePackageItemDto[]
}

export interface ListServicePackagesParams {
  purposeType?: string
  gender?: string
  activeOnly?: boolean
}

export interface UpsertServicePackageRequest {
  packageCode: string
  packageName: string
  templateVersionId: string
  purposeType: ExamPurposeType
  applicableGender: ApplicableGender
  basePrice: number
  isActive: boolean
}

export interface AddServicePackageItemRequest {
  itemType: ServicePackageItemType
  specialtyId: string | null
  diagnosticServiceId: string | null
  isRequired: boolean
  allowExemption: boolean
  applicableGender: ApplicableGender
  itemPriceSnapshot: number | null
}
