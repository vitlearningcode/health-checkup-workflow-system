import axios from 'axios'
import { apiClient } from './apiClient'

function parseFileNameFromDisposition(
  headerValue: string | undefined,
  fallbackFileName: string,
): string {
  if (!headerValue) {
    return fallbackFileName
  }

  const utf8Match = /filename\*\s*=\s*UTF-8''([^;]+)/i.exec(headerValue)
  if (utf8Match?.[1]) {
    try {
      return decodeURIComponent(utf8Match[1].trim().replace(/^"|"$/g, ''))
    } catch {
      return utf8Match[1].trim().replace(/^"|"$/g, '')
    }
  }

  const asciiMatch = /filename\s*=\s*"?([^";]+)"?/i.exec(headerValue)
  if (asciiMatch?.[1]) {
    return asciiMatch[1].trim()
  }

  return fallbackFileName
}

async function unpackBlobError(error: unknown): Promise<void> {
  if (axios.isAxiosError(error) && error.response && error.response.data instanceof Blob) {
    const text = await error.response.data.text()
    try {
      const parsed: unknown = JSON.parse(text)
      ;(error.response as { data: unknown }).data = parsed
    } catch {
      ;(error.response as { data: unknown }).data = {
        detail: text.trim().length > 0 ? text.trim() : undefined,
      }
    }
  }
}

export async function downloadBlob(
  url: string,
  fallbackFileName: string,
  params?: Record<string, string | number | boolean | undefined>,
): Promise<void> {
  try {
    const response = await apiClient.get<Blob>(url, {
      params,
      responseType: 'blob',
    })

    const contentDisposition =
      typeof response.headers['content-disposition'] === 'string'
        ? response.headers['content-disposition']
        : undefined
    const resolvedFileName = parseFileNameFromDisposition(contentDisposition, fallbackFileName)

    const blobUrl = URL.createObjectURL(response.data)
    const link = document.createElement('a')
    link.href = blobUrl
    link.download = resolvedFileName
    document.body.appendChild(link)
    link.click()
    document.body.removeChild(link)
    URL.revokeObjectURL(blobUrl)
  } catch (error: unknown) {
    await unpackBlobError(error)
    throw error
  }
}

export async function openBlobInNewTab(
  url: string,
  params?: Record<string, string | number | boolean | undefined>,
): Promise<void> {
  try {
    const response = await apiClient.get<Blob>(url, {
      params,
      responseType: 'blob',
    })

    const contentType =
      typeof response.headers['content-type'] === 'string'
        ? response.headers['content-type']
        : 'application/pdf'
    const typedBlob = new Blob([response.data], { type: contentType })
    const blobUrl = URL.createObjectURL(typedBlob)
    window.open(blobUrl, '_blank', 'noopener,noreferrer')
    window.setTimeout(() => {
      URL.revokeObjectURL(blobUrl)
    }, 60_000)
  } catch (error: unknown) {
    await unpackBlobError(error)
    throw error
  }
}
