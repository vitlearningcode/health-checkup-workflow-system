import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getCaseVitalSignsApi, getVitalsQueueApi, upsertVitalSignsApi } from './api'
import type { GetVitalsQueueParams, UpsertVitalSignsRequest } from './types'

export const vitalsKeys = {
  all: ['vitals'] as const,
  queue: (params?: GetVitalsQueueParams) => ['vitals', 'queue', params ?? {}] as const,
  caseDetail: (caseId: string) => ['vitals', 'case', caseId] as const,
}

export function useVitalsQueueQuery(params?: GetVitalsQueueParams) {
  return useQuery({
    queryKey: vitalsKeys.queue(params),
    queryFn: () => getVitalsQueueApi(params),
  })
}

export function useCaseVitalSignsQuery(caseId: string | null, enabled: boolean) {
  return useQuery({
    queryKey: vitalsKeys.caseDetail(caseId ?? ''),
    queryFn: () => getCaseVitalSignsApi(caseId ?? ''),
    enabled: Boolean(caseId) && enabled,
    retry: false,
  })
}

export function useUpsertVitalSignsMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({
      caseId,
      payload,
    }: {
      caseId: string
      payload: UpsertVitalSignsRequest
    }) => upsertVitalSignsApi(caseId, payload),
    onSuccess: async () => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: vitalsKeys.all }),
        qc.invalidateQueries({ queryKey: ['reception', 'exam-cases'] }),
        qc.invalidateQueries({ queryKey: ['clinical-stations'] }),
      ])
    },
  })
}
