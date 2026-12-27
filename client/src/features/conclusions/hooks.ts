import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { receptionKeys } from '../reception/hooks'
import {
  concludeExamCaseApi,
  getConclusionsQueueApi,
  getExamCaseAuditLogsApi,
  getExamCaseConclusionReviewApi,
  getExamCaseReadinessApi,
  getPatientExamHistoryApi,
  openExamCaseAmendmentApi,
} from './api'
import type {
  ConcludeExamCaseRequest,
  GetConclusionsQueueParams,
  OpenExamCaseAmendmentRequest,
} from './types'

export const conclusionsKeys = {
  all: ['conclusions'] as const,
  queue: (params?: GetConclusionsQueueParams) =>
    ['conclusions', 'queue', params ?? {}] as const,
  review: (caseId: string) => ['conclusions', 'review', caseId] as const,
  readiness: (caseId: string) => ['conclusions', 'readiness', caseId] as const,
  auditLogs: (caseId: string) => ['conclusions', 'audit-logs', caseId] as const,
  patientHistory: (patientId: string) =>
    ['conclusions', 'patient-history', patientId] as const,
}

export function useConclusionsQueueQuery(
  params?: GetConclusionsQueueParams,
  enabled = true,
) {
  return useQuery({
    queryKey: conclusionsKeys.queue(params),
    queryFn: () => getConclusionsQueueApi(params),
    enabled,
  })
}

export function useExamCaseConclusionReviewQuery(caseId: string | undefined) {
  return useQuery({
    queryKey: conclusionsKeys.review(caseId ?? ''),
    queryFn: () => getExamCaseConclusionReviewApi(caseId ?? ''),
    enabled: Boolean(caseId),
  })
}

export function useExamCaseReadinessQuery(caseId: string | undefined, enabled = true) {
  return useQuery({
    queryKey: conclusionsKeys.readiness(caseId ?? ''),
    queryFn: () => getExamCaseReadinessApi(caseId ?? ''),
    enabled: Boolean(caseId) && enabled,
  })
}

export function useExamCaseAuditLogsQuery(caseId: string | undefined, enabled = true) {
  return useQuery({
    queryKey: conclusionsKeys.auditLogs(caseId ?? ''),
    queryFn: () => getExamCaseAuditLogsApi(caseId ?? ''),
    enabled: Boolean(caseId) && enabled,
  })
}

export function usePatientExamHistoryQuery(patientId: string | undefined, enabled = true) {
  return useQuery({
    queryKey: conclusionsKeys.patientHistory(patientId ?? ''),
    queryFn: () => getPatientExamHistoryApi(patientId ?? ''),
    enabled: Boolean(patientId) && enabled,
  })
}

export function useConcludeExamCaseMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({
      caseId,
      payload,
    }: {
      caseId: string
      payload: ConcludeExamCaseRequest
    }) => concludeExamCaseApi(caseId, payload),
    onSuccess: async (_data, variables) => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: conclusionsKeys.all }),
        qc.invalidateQueries({ queryKey: receptionKeys.examCasesAll }),
        qc.invalidateQueries({ queryKey: receptionKeys.examCaseDetail(variables.caseId) }),
        qc.invalidateQueries({ queryKey: ['dashboard'] }),
      ])
    },
  })
}

export function useOpenExamCaseAmendmentMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({
      caseId,
      payload,
    }: {
      caseId: string
      payload: OpenExamCaseAmendmentRequest
    }) => openExamCaseAmendmentApi(caseId, payload),
    onSuccess: async (_data, variables) => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: conclusionsKeys.all }),
        qc.invalidateQueries({ queryKey: receptionKeys.examCasesAll }),
        qc.invalidateQueries({ queryKey: receptionKeys.examCaseDetail(variables.caseId) }),
        qc.invalidateQueries({ queryKey: ['dashboard'] }),
      ])
    },
  })
}
