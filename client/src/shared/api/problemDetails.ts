import axios from 'axios'

export interface ProblemDetails {
  type?: string
  title?: string
  status?: number
  detail?: string
  instance?: string
  code?: string
  traceId?: string
  errors?: Record<string, string[]>
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null
}

export function parseProblemDetails(data: unknown): ProblemDetails | null {
  if (!isRecord(data)) {
    return null
  }

  const errorsRaw = data.errors
  let parsedErrors: Record<string, string[]> | undefined
  if (isRecord(errorsRaw)) {
    parsedErrors = {}
    for (const [key, val] of Object.entries(errorsRaw)) {
      if (Array.isArray(val)) {
        const messages = val.filter((item): item is string => typeof item === 'string' && item.trim().length > 0)
        if (messages.length > 0) {
          parsedErrors[key] = messages
        }
      }
    }
  }

  return {
    type: typeof data.type === 'string' ? data.type : undefined,
    title: typeof data.title === 'string' ? data.title : undefined,
    status: typeof data.status === 'number' ? data.status : undefined,
    detail: typeof data.detail === 'string' ? data.detail : undefined,
    instance: typeof data.instance === 'string' ? data.instance : undefined,
    code: typeof data.code === 'string' ? data.code : undefined,
    traceId: typeof data.traceId === 'string' ? data.traceId : undefined,
    errors: parsedErrors,
  }
}

export function getHttpStatus(error: unknown): number | null {
  if (axios.isAxiosError(error) && error.response) {
    return error.response.status
  }
  return null
}

export function isConcurrencyConflictError(error: unknown): boolean {
  if (!axios.isAxiosError(error) || error.response?.status !== 409) {
    return false
  }
  const problem = parseProblemDetails(error.response.data)
  if (!problem?.code) {
    return true
  }
  return problem.code.includes('ConcurrencyConflict')
}

export function extractApiErrorMessage(
  error: unknown,
  fallbackMessage = 'Đã xảy ra lỗi khi xử lý yêu cầu. Vui lòng thử lại.',
): string {
  if (axios.isAxiosError(error)) {
    if (!error.response) {
      return 'Không thể kết nối tới máy chủ API. Vui lòng kiểm tra kết nối mạng hoặc dịch vụ Backend.'
    }

    const problem = parseProblemDetails(error.response.data)
    if (problem) {
      if (problem.errors && Object.keys(problem.errors).length > 0) {
        const flatMessages = Object.values(problem.errors).flat()
        if (flatMessages.length > 0) {
          return Array.from(new Set(flatMessages)).join(' ')
        }
      }

      if (problem.detail && problem.detail.trim().length > 0) {
        return problem.detail.trim()
      }

      if (problem.title && problem.title.trim().length > 0) {
        return problem.title.trim()
      }
    }

    if (error.response.status === 401) {
      return 'Phiên đăng nhập đã hết hạn hoặc thông tin xác thực không hợp lệ.'
    }
    if (error.response.status === 403) {
      return 'Tài khoản hiện tại không có quyền thực hiện thao tác này.'
    }
    if (error.response.status === 404) {
      return 'Không tìm thấy dữ liệu yêu cầu trên hệ thống.'
    }
    if (error.response.status >= 500) {
      return 'Máy chủ gặp sự cố nội bộ. Vui lòng thử lại sau.'
    }
  }

  if (error instanceof Error && error.message.trim().length > 0) {
    return error.message
  }

  return fallbackMessage
}
