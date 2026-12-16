export interface AssignedSpecialtyDto {
  specialtyId: string
  code: string
  name: string
  isLeaf: boolean
  assignmentDecisionNo: string
  effectiveFrom: string
  effectiveTo: string | null
}

export interface AuthorizedLeafSpecialtyDto {
  specialtyId: string
  parentSpecialtyId: string | null
  code: string
  name: string
  displayOrder: number
}

export interface PractitionerProfileDto {
  practitionerId: string
  practitionerCode: string
  fullName: string
  professionalTitle: string
  licenseNumber: string
  licenseIssuedDate: string
  licenseExpiryDate: string | null
  isLicenseValid: boolean
  canConcludeKsk: boolean
  signatureImageUrl: string | null
  isActive: boolean
  assignedSpecialties: AssignedSpecialtyDto[]
  authorizedLeafSpecialties: AuthorizedLeafSpecialtyDto[]
}

export interface CurrentUserResponse {
  id: string
  username: string
  fullName: string
  email: string | null
  roles: string[]
  isActive: boolean
  practitioner: PractitionerProfileDto | null
}

export interface LoginRequest {
  username: string
  password: string
}

export interface LoginResponse {
  accessToken: string
  tokenType: string
  expiresAt: string
  user: CurrentUserResponse
}
