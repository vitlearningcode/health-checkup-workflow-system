import { useQuery } from '@tanstack/react-query'
import { getManagementDashboardOverviewApi } from './api'
import type { DashboardFilterParams } from './types'

export const dashboardKeys = {
  all: ['dashboard'] as const,
  overview: (params?: DashboardFilterParams) =>
    ['dashboard', 'overview', params ?? {}] as const,
}

export function useManagementDashboardOverviewQuery(
  params?: DashboardFilterParams,
  enabled = true,
) {
  return useQuery({
    queryKey: dashboardKeys.overview(params),
    queryFn: () => getManagementDashboardOverviewApi(params),
    enabled,
  })
}
