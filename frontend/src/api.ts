export interface Admin { displayName: string; email: string }
export interface MatterActivity { id: string; kind: string; createdAt: string; label: string | null }
export interface AdminNotification {
  id: string; matterId: string; matterTitle: string; kind: 'client-uploaded' | 'client-signed'
  createdAt: string; readAt: string | null
}
export interface UploadRequest {
  id: string; label: string; expiresAt: string; status: string; documentId: string | null
  reviewedAt: string | null; correctsRequestId: string | null; correctionInstructions: string | null
  recipientEmail: string | null; emailSentAt: string | null; reminderSentAt: string | null
  emailFailedAt: string | null; emailPending: boolean
}
export interface AdminSignature { documentId: string; signerName: string; signedAt: string }
export interface SignaturePreview { signerName: string; documentName: string; version: number; expiresAt: string; signedAt: string | null }
export interface SignatureRequest { id: string; documentId: string; signerName: string; email: string; expiresAt: string; sentAt: string | null; viewedAt: string | null; startedAt: string | null; signedAt: string | null; status: 'Prepared' | 'Sent' | 'Viewed' | 'Started' | 'Signed' | 'Delivery failed' | 'Expired' | 'Revoked' }
export interface ClientDetails { id: string; name: string }
export interface DocumentDetails { id: string; name: string; size: number; version: number; createdAt: string }
export interface MatterNote { id: string; body: string; authorName: string; createdAt: string }
export interface MatterTask { id: string; title: string; dueDate: string | null; completedAt: string | null }
export type OpenMatterInput = Pick<Matter, 'title' | 'practice' | 'summary' | 'priority' | 'deadline'>
export interface Matter {
  id: string; reference: string; title: string; client: string; practice: string; summary: string
  status: 'open' | 'inReview' | 'closed'; priority: 'normal' | 'high'; openedAt: string; deadline: string | null
}
export interface Dashboard {
  asOf: string; openMatters: number; clients: number; dueInSevenDays: number
  recentMatters: Matter[]; upcomingDeadlines: Matter[]
  pendingActions: PendingActionGroup[]
}

export interface PendingActionGroup {
  kind: 'review' | 'upload' | 'signature' | 'task'
  count: number
  items: { id: string; matterId: string; matterTitle: string; label: string; dueDate: string | null; expiresAt: string | null }[]
}

export class ApiError extends Error {
  constructor(readonly status: number) { super(`Workspace request failed (${status})`) }
}

async function fetchResponse(path: string, init?: RequestInit): Promise<Response> {
  const response = await fetch('/api/' + path, { credentials: 'same-origin', cache: 'no-store', ...init })
  if (!response.ok) throw new ApiError(response.status)
  return response
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetchResponse(path, init)
  return response.status === 204 ? undefined as T : response.json() as Promise<T>
}

async function write<T>(path: string, body?: unknown, method = 'POST') {
  // Tokens are bound to the current identity. Fetch a fresh one across sign-in/out.
  const { token } = await request<{ token: string }>('auth/csrf')
  return request<T>(path, {
    method,
    headers: { 'X-CSRF-Token': token, ...(body ? { 'Content-Type': 'application/json' } : {}) },
    body: body ? JSON.stringify(body) : undefined,
  })
}

export const api = {
  matterActivity: (matterId: string, page: number, signal: AbortSignal) =>
    request<{ items: MatterActivity[]; hasNext: boolean }>(`matters/${matterId}/activity?page=${page}`, { signal }),
  notifications: (page: number, signal: AbortSignal, matterId?: string) =>
    request<{ items: AdminNotification[]; unreadCount: number; hasNext: boolean }>(
      'notifications?' + new URLSearchParams({ page: String(page), ...(matterId ? { matterId } : {}) }), { signal }),
  markNotificationRead: (id: string) => write<void>(`notifications/${id}/read`),
  uploadRequests: (matterId: string, page: number, signal: AbortSignal) =>
    request<{ items: UploadRequest[]; hasNext: boolean; emailEnabled: boolean }>(`matters/${matterId}/upload-requests?page=${page}`, { signal }),
  createUploadRequest: (matterId: string, label: string, email?: string) =>
    write<{ token: string }>(`matters/${matterId}/upload-requests`, { label, email }),
  revokeUploadRequest: (matterId: string, id: string) =>
    write<void>(`matters/${matterId}/upload-requests/${id}/revoke`),
  reviewUploadRequest: (matterId: string, id: string, decision: 'accept' | 'correct', instructions?: string, email?: string) =>
    write<{ token: string } | undefined>(`matters/${matterId}/upload-requests/${id}/review`, { decision, instructions, email }),
  inspectUpload: (token: string, signal: AbortSignal) =>
    request<{ label: string; correctionInstructions: string | null }>('public/upload/inspect', {
      method: 'POST', credentials: 'omit', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ token }), signal,
    }),
  submitUpload: (token: string, file: File) => {
    const body = new FormData()
    body.append('token', token)
    body.append('file', file)
    return request<void>('public/upload', { method: 'POST', credentials: 'omit', body })
  },
  inspectSignature: (token: string) => request<SignaturePreview>('public/signature/inspect', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ token }) }),
  startSignature: (token: string) => request<void>('public/signature/start', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ token }) }),
  completeSignature: (token: string, signerName: string, typedSignature: string) => request<void>('public/signature/complete', {
    method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ token, signerName, typedSignature, consent: true }),
  }),
  signaturePdf: async (token: string) => {
    const response = await fetchResponse('public/signature/pdf', {
      method: 'POST', credentials: 'omit', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ token }),
    })
    return response.blob()
  },
  signatureRequests: (matterId: string, id: string, signal: AbortSignal) => request<SignatureRequest[]>(`matters/${matterId}/documents/${id}/signature-requests`, { signal }),
  async adminSignature(matterId: string, id: string, signal: AbortSignal) {
    try { return await request<AdminSignature>(`matters/${matterId}/documents/${id}/admin-signature`, { signal }) }
    catch (error) { if (error instanceof ApiError && error.status === 404) return null; throw error }
  },
  signAsAdmin: (matterId: string, id: string, typedSignature: string, consent: boolean) =>
    write<AdminSignature>(`matters/${matterId}/documents/${id}/admin-signature`, { typedSignature, consent }),
  createSignatureRequest: (matterId: string, id: string, signerName: string, email: string) => write<SignatureRequest>(`matters/${matterId}/documents/${id}/signature-requests`, { signerName, email }),
  revokeSignatureRequest: (matterId: string, id: string, requestId: string) => write<void>(`matters/${matterId}/documents/${id}/signature-requests/${requestId}/revoke`),
  renameDocument: (matterId: string, id: string, name: string) => write<void>(`matters/${matterId}/documents/${id}/name`, { name }, 'PUT'),
  documents: (id: string, page: number, search: string, signal: AbortSignal) => request<{ items: DocumentDetails[]; hasNext: boolean }>(`matters/${id}/documents?` + new URLSearchParams({ page: String(page), search }), { signal }),
  documentHistory: (matterId: string, id: string, page: number, signal: AbortSignal) => request<{ items: DocumentDetails[]; hasNext: boolean }>(`matters/${matterId}/documents/${id}/versions?page=${page}`, { signal }),
  uploadDocument: async (id: string, file: File, previousId?: string) => {
    const { token } = await request<{ token: string }>('auth/csrf')
    const body = new FormData(); body.append('file', file)
    return request(`matters/${id}/documents${previousId ? `/${previousId}/versions` : ''}`, { method: 'POST', headers: { 'X-CSRF-Token': token }, body })
  },
  notes: (matterId: string, page: number, signal: AbortSignal) =>
    request<{ items: MatterNote[]; hasNext: boolean }>(`matters/${matterId}/notes?page=${page}`, { signal }),
  addNote: (matterId: string, body: string) => write<MatterNote>(`matters/${matterId}/notes`, { body }),
  tasks: (matterId: string, page: number, signal: AbortSignal) =>
    request<{ items: MatterTask[]; hasNext: boolean }>(`matters/${matterId}/tasks?page=${page}`, { signal }),
  addTask: (matterId: string, title: string, dueDate: string | null) =>
    write<MatterTask>(`matters/${matterId}/tasks`, { title, dueDate }),
  completeTask: (matterId: string, id: string, completed: boolean) =>
    write<void>(`matters/${matterId}/tasks/${id}/completion`, { completed }, 'PUT'),
  matter: (id: string, signal: AbortSignal) => request<Matter>('matters/' + id, { signal }),
  matters: (search: string, status: string, page: number, signal: AbortSignal, priority = '', sort = 'newest') => {
    const params = new URLSearchParams({ search, page: String(page) })
    if (status) params.set('status', status)
    if (priority) params.set('priority', priority)
    if (sort !== 'newest') params.set('sort', sort)
    return request<{ items: Matter[]; hasNext: boolean }>('matters?' + params, { signal })
  },
  archiveMatter: (id: string) => write<void>('matters/' + id + '/archive'),
  async session(signal: AbortSignal) {
    try { return await request<Admin>('auth/session', { signal }) }
    catch (e) { if (e instanceof ApiError && e.status === 401) return null; throw e }
  },
  login: (email: string, password: string) => write<Admin>('auth/login', { email, password }),
  logout: () => write<void>('auth/logout'),
  clients: (search: string, page: number, signal: AbortSignal) =>
    request<ClientDetails[]>('clients?' + new URLSearchParams({ search, page: String(page) }), { signal }),
  createClient: (name: string) => write<ClientDetails>('clients', { name }),
  openMatter: (clientId: string, input: OpenMatterInput) => write<string>('clients/' + clientId + '/matters', input),
  editMatter: (id: string, input: OpenMatterInput & Pick<Matter, 'status'>) => write<void>('matters/' + id, input, 'PUT'),
  renameClient: (id: string, name: string) => write<void>('clients/' + id, { name }, 'PUT'),
  dashboard: (signal: AbortSignal) => request<Dashboard>('dashboard', { signal }),
}
