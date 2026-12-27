import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { receptionKeys } from '../reception/hooks'
import {
  cancelCorporateBatchImportApi,
  checkInCorporateCaseApi,
  commitCorporateBatchImportApi,
  createCorporateContractApi,
  getBatchImportJobApi,
  getCorporateCheckInQueueApi,
  getCorporateContractByIdApi,
  listCorporateContractsApi,
  updateCorporateContractApi,
  validateCorporateBatchImportApi,
} from './api'
import type {
  CheckInCorporateCaseRequest,
  GetCorporateCheckInQueueParams,
  ListCorporateContractsParams,
  UpsertCorporateContractRequest,
} from './types'

export const corporateKeys = {
  all: ['corporate'] as const,
  contractsAll: ['corporate', 'contracts'] as const,
  contractsList: (params?: ListCorporateContractsParams) =>
    ['corporate', 'contracts', 'list', params ?? {}] as const,
  contractDetail: (id: string) => ['corporate', 'contracts', 'detail', id] as const,
  batchJob: (batchId: string) => ['corporate', 'batch-imports', batchId] as const,
  checkInQueueAll: (contractId: string) =>
    ['corporate', 'check-in-queue', contractId] as const,
  checkInQueue: (contractId: string, params?: GetCorporateCheckInQueueParams) =>
    ['corporate', 'check-in-queue', contractId, params ?? {}] as const,
}

export function useCorporateContractsQuery(
  params?: ListCorporateContractsParams,
  enabled = true,
) {
  return useQuery({
    queryKey: corporateKeys.contractsList(params),
    queryFn: () => listCorporateContractsApi(params),
    enabled,
  })
}

export function useCorporateContractDetailQuery(id: string | undefined) {
  return useQuery({
    queryKey: corporateKeys.contractDetail(id ?? ''),
    queryFn: () => getCorporateContractByIdApi(id ?? ''),
    enabled: Boolean(id),
  })
}

export function useCreateCorporateContractMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (payload: UpsertCorporateContractRequest) =>
      createCorporateContractApi(payload),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: corporateKeys.contractsAll })
    },
  })
}

export function useUpdateCorporateContractMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ id, payload }: { id: string; payload: UpsertCorporateContractRequest }) =>
      updateCorporateContractApi(id, payload),
    onSuccess: async (updated) => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: corporateKeys.contractsAll }),
        qc.invalidateQueries({ queryKey: corporateKeys.contractDetail(updated.id) }),
      ])
    },
  })
}

export function useBatchImportJobQuery(batchId: string | undefined) {
  return useQuery({
    queryKey: corporateKeys.batchJob(batchId ?? ''),
    queryFn: () => getBatchImportJobApi(batchId ?? ''),
    enabled: Boolean(batchId),
  })
}

export function useValidateBatchImportMutation(contractId: string) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (file: File) => validateCorporateBatchImportApi(contractId, file),
    onSuccess: (job) => {
      qc.setQueryData(corporateKeys.batchJob(job.id), job)
    },
  })
}

export function useCancelBatchImportMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ batchId, reason }: { batchId: string; reason?: string }) =>
      cancelCorporateBatchImportApi(batchId, reason),
    onSuccess: (job) => {
      qc.setQueryData(corporateKeys.batchJob(job.id), job)
    },
  })
}

export function useCommitBatchImportMutation(contractId: string) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (batchId: string) => commitCorporateBatchImportApi(batchId),
    onSuccess: async (job) => {
      qc.setQueryData(corporateKeys.batchJob(job.id), job)
      await Promise.all([
        qc.invalidateQueries({ queryKey: corporateKeys.checkInQueueAll(contractId) }),
        qc.invalidateQueries({ queryKey: receptionKeys.examCasesAll }),
      ])
    },
  })
}

export function useCorporateCheckInQueueQuery(
  contractId: string | undefined,
  params?: GetCorporateCheckInQueueParams,
) {
  return useQuery({
    queryKey: corporateKeys.checkInQueue(contractId ?? '', params),
    queryFn: () => getCorporateCheckInQueueApi(contractId ?? '', params),
    enabled: Boolean(contractId),
  })
}

export function useCheckInCorporateCaseMutation(contractId: string) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({
      examCaseId,
      payload,
    }: {
      examCaseId: string
      payload: CheckInCorporateCaseRequest
    }) => checkInCorporateCaseApi(examCaseId, payload),
    onSuccess: async (updated) => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: corporateKeys.checkInQueueAll(contractId) }),
        qc.invalidateQueries({ queryKey: receptionKeys.examCasesAll }),
        qc.invalidateQueries({ queryKey: receptionKeys.examCaseDetail(updated.id) }),
        qc.invalidateQueries({ queryKey: ['billing'] }),
      ])
    },
  })
}
