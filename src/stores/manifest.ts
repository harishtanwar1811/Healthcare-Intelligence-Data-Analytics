import { defineStore } from 'pinia'
import { ref } from 'vue'
import api from '../api/client'
import type { AuditEvent, ManifestDetail, ManifestSummary } from '../types'

export const useManifestStore = defineStore('manifest', () => {
  const manifests = ref<ManifestSummary[]>([])
  const activeManifest = ref<ManifestDetail | null>(null)
  const auditLog = ref<AuditEvent[]>([])
  const loading = ref(false)
  const detailLoading = ref(false)
  const auditLoading = ref(false)
  const error = ref<string | null>(null)

  async function loadManifests() {
    loading.value = true
    error.value = null
    try {
      const { data } = await api.get<ManifestSummary[]>('/manifests')
      manifests.value = data
    } catch (e: unknown) {
      error.value = axiosMessage(e)
    } finally {
      loading.value = false
    }
  }

  async function loadManifest(id: number) {
    detailLoading.value = true
    error.value = null
    try {
      const [{ data: detail }] = await Promise.all([
        api.get<ManifestDetail>(`/manifests/${id}`),
        loadAuditLog(id),
      ])
      activeManifest.value = detail
    } catch (e: unknown) {
      error.value = axiosMessage(e)
    } finally {
      detailLoading.value = false
    }
  }

  async function loadAuditLog(id: number) {
    auditLoading.value = true
    try {
      const { data } = await api.get<AuditEvent[]>(`/manifests/${id}/audit`)
      auditLog.value = data
    } catch {
      auditLog.value = []
    } finally {
      auditLoading.value = false
    }
  }

  async function receiveSpecimen(specimenId: number): Promise<string | null> {
    if (!activeManifest.value) return null
    const manifestId = activeManifest.value.id
    try {
      const { data } = await api.post<ManifestDetail>(
        `/manifests/${manifestId}/specimens/${specimenId}/receive`
      )
      activeManifest.value = data
      syncSummary(data)
      await loadAuditLog(manifestId)
      return null
    } catch (e: unknown) {
      return axiosMessage(e)
    }
  }

  async function flagSpecimen(specimenId: number): Promise<string | null> {
    if (!activeManifest.value) return null
    const manifestId = activeManifest.value.id
    try {
      const { data } = await api.post<ManifestDetail>(
        `/manifests/${manifestId}/specimens/${specimenId}/flag`
      )
      activeManifest.value = data
      syncSummary(data)
      await loadAuditLog(manifestId)
      return null
    } catch (e: unknown) {
      return axiosMessage(e)
    }
  }

  async function closeManifest(): Promise<string | null> {
    if (!activeManifest.value) return null
    const manifestId = activeManifest.value.id
    try {
      const { data } = await api.post<ManifestDetail>(
        `/manifests/${manifestId}/close`
      )
      activeManifest.value = data
      syncSummary(data)
      await loadAuditLog(manifestId)
      return null
    } catch (e: unknown) {
      return axiosMessage(e)
    }
  }

  function syncSummary(detail: ManifestDetail) {
    const idx = manifests.value.findIndex((m) => m.id === detail.id)
    if (idx !== -1) {
      const { specimens: _s, ...summary } = detail
      manifests.value[idx] = summary
    }
  }

  function axiosMessage(e: unknown): string {
    if (e && typeof e === 'object' && 'response' in e) {
      const resp = (e as { response?: { data?: { error?: string } } }).response
      return resp?.data?.error ?? 'An error occurred.'
    }
    return String(e)
  }

  return {
    manifests,
    activeManifest,
    auditLog,
    loading,
    detailLoading,
    auditLoading,
    error,
    loadManifests,
    loadManifest,
    loadAuditLog,
    receiveSpecimen,
    flagSpecimen,
    closeManifest,
  }
})
