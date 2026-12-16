export interface UserAccountDto {
  id: string
  username: string
  fullName: string
  email: string | null
  roles: string[]
  isActive: boolean
  createdAt: string
  practitionerId: string | null
  practitionerCode: string | null
}

export interface ListUsersParams {
  role?: string
  activeOnly?: boolean
  search?: string
}

export interface CreateUserRequest {
  username: string
  password: string
  fullName: string
  email: string | null
  roles: string[]
  isActive: boolean
}

export interface UpdateUserStatusRequest {
  isActive: boolean
}

export interface PractitionerSpecialtyAssignmentDto {
  id: string
  practitionerId: string
  specialtyId: string
  specialtyCode: string
  specialtyName: string
  specialtyIsLeaf: boolean
  assignmentDecisionNo: string
  effectiveFrom: string
  effectiveTo: string | null
  isActive: boolean
}

export interface PractitionerDto {
  id: string
  userAccountId: string | null
  username: string | null
  practitionerCode: string
  fullName: string
  professionalTitle: string
  licenseNumber: string
  licenseIssuedDate: string
  licenseExpiryDate: string | null
  canConcludeKsk: boolean
  signatureImageUrl: string | null
  isActive: boolean
  specialties: PractitionerSpecialtyAssignmentDto[]
}

export interface ListPractitionersParams {
  activeOnly?: boolean
  canConcludeKsk?: boolean
  search?: string
}

export interface UpsertPractitionerRequest {
  userAccountId: string | null
  practitionerCode: string
  fullName: string
  professionalTitle: string
  licenseNumber: string
  licenseIssuedDate: string
  licenseExpiryDate: string | null
  canConcludeKsk: boolean
  signatureImageUrl: string | null
  isActive: boolean
}

export interface AssignPractitionerSpecialtyRequest {
  specialtyId: string
  assignmentDecisionNo: string
  effectiveFrom: string
  effectiveTo: string | null
  isActive: boolean
}

export interface SpecialtyDto {
  id: string
  parentSpecialtyId: string | null
  code: string
  name: string
  isLeaf: boolean
  defaultPrice: number
  displayOrder: number
  isActive: boolean
  children: SpecialtyDto[]
}

export interface ListSpecialtiesParams {
  tree?: boolean
  onlyLeaf?: boolean
  activeOnly?: boolean
}

export interface UpsertSpecialtyRequest {
  parentSpecialtyId: string | null
  code: string
  name: string
  isLeaf: boolean
  defaultPrice: number
  displayOrder: number
  isActive: boolean
}

export interface UpdateSpecialtyPriceRequest {
  defaultPrice: number
}
