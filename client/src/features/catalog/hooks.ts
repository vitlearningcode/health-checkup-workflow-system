import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  activateTemplateApi,
  addClinicalParameterApi,
  addServicePackageItemApi,
  cloneTemplateApi,
  createServicePackageApi,
  createTemplateApi,
  deleteClinicalParameterApi,
  getServicePackageByIdApi,
  getTemplateByIdApi,
  listServicePackagesApi,
  listTemplatesApi,
  removeServicePackageItemApi,
  updateClinicalParameterApi,
  updateServicePackageApi,
} from './api'
import type {
  AddServicePackageItemRequest,
  ClinicalParameterRequest,
  CreateTemplateRequest,
  GetTemplateByIdParams,
  ListServicePackagesParams,
  ListTemplatesParams,
  UpsertServicePackageRequest,
} from './types'

export const catalogKeys = {
  templatesAll: ['catalog', 'templates'] as const,
  templatesList: (params?: ListTemplatesParams) =>
    ['catalog', 'templates', 'list', params ?? {}] as const,
  templateDetailAll: (id: string) => ['catalog', 'templates', 'detail', id] as const,
  templateDetail: (id: string, params?: GetTemplateByIdParams) =>
    ['catalog', 'templates', 'detail', id, params ?? {}] as const,
  packagesAll: ['catalog', 'service-packages'] as const,
  packagesList: (params?: ListServicePackagesParams) =>
    ['catalog', 'service-packages', 'list', params ?? {}] as const,
  packageDetail: (id: string) =>
    ['catalog', 'service-packages', 'detail', id] as const,
}

export function useTemplatesQuery(params?: ListTemplatesParams) {
  return useQuery({
    queryKey: catalogKeys.templatesList(params),
    queryFn: () => listTemplatesApi(params),
  })
}

export function useTemplateDetailQuery(
  id: string | undefined,
  params?: GetTemplateByIdParams,
) {
  return useQuery({
    queryKey: catalogKeys.templateDetail(id ?? '', params),
    queryFn: () => getTemplateByIdApi(id ?? '', params),
    enabled: Boolean(id),
  })
}

export function useCreateTemplateMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (payload: CreateTemplateRequest) => createTemplateApi(payload),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: catalogKeys.templatesAll })
    },
  })
}

export function useCloneTemplateMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => cloneTemplateApi(id),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: catalogKeys.templatesAll })
    },
  })
}

export function useActivateTemplateMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => activateTemplateApi(id),
    onSuccess: async () => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: catalogKeys.templatesAll }),
        qc.invalidateQueries({ queryKey: catalogKeys.packagesAll }),
      ])
    },
  })
}

export function useAddClinicalParameterMutation(templateId: string) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (payload: ClinicalParameterRequest) =>
      addClinicalParameterApi(templateId, payload),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: catalogKeys.templatesAll })
    },
  })
}

export function useUpdateClinicalParameterMutation(templateId: string) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({
      paramId,
      payload,
    }: {
      paramId: string
      payload: ClinicalParameterRequest
    }) => updateClinicalParameterApi(templateId, paramId, payload),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: catalogKeys.templatesAll })
    },
  })
}

export function useDeleteClinicalParameterMutation(templateId: string) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (paramId: string) => deleteClinicalParameterApi(templateId, paramId),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: catalogKeys.templatesAll })
    },
  })
}

export function useServicePackagesQuery(params?: ListServicePackagesParams) {
  return useQuery({
    queryKey: catalogKeys.packagesList(params),
    queryFn: () => listServicePackagesApi(params),
  })
}

export function useServicePackageDetailQuery(id: string | undefined) {
  return useQuery({
    queryKey: catalogKeys.packageDetail(id ?? ''),
    queryFn: () => getServicePackageByIdApi(id ?? ''),
    enabled: Boolean(id),
  })
}

export function useCreateServicePackageMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (payload: UpsertServicePackageRequest) =>
      createServicePackageApi(payload),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: catalogKeys.packagesAll })
    },
  })
}

export function useUpdateServicePackageMutation(packageId: string) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (payload: UpsertServicePackageRequest) =>
      updateServicePackageApi(packageId, payload),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: catalogKeys.packagesAll })
    },
  })
}

export function useAddServicePackageItemMutation(packageId: string) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (payload: AddServicePackageItemRequest) =>
      addServicePackageItemApi(packageId, payload),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: catalogKeys.packagesAll })
    },
  })
}

export function useRemoveServicePackageItemMutation(packageId: string) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (itemId: string) => removeServicePackageItemApi(packageId, itemId),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: catalogKeys.packagesAll })
    },
  })
}
