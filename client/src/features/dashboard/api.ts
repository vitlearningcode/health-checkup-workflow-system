import { apiClient } from '../../shared/api/apiClient'
import type { DashboardFilterParams, DashboardOverviewDto } from './types'

export async function getManagementDashboardOverviewApi(
  params?: DashboardFilterParams,
): Promise<DashboardOverviewDto> {
  const { data } = await apiClient.get<DashboardOverviewDto>('/api/v1/dashboard/overview', {
    params: {
      fromDate: params?.fromDate || undefined,
      toDate: params?.toDate || undefined,
      contractId: params?.contractId || undefined,
    },
  })
  return data
}
