import type { AuditEntry, BusinessRequest, Dashboard, TaskItem, Workflow } from './types'

const API = import.meta.env.VITE_API_URL ?? 'http://localhost:8080'

async function call<T>(path: string, options?: RequestInit): Promise<T> {
  const response = await fetch(`${API}${path}`, {
    headers: { 'Content-Type': 'application/json', ...(options?.headers ?? {}) },
    ...options
  })

  if (!response.ok) {
    const body = await response.text()
    throw new Error(body || `Request failed with ${response.status}`)
  }

  return response.json() as Promise<T>
}

export const api = {
  dashboard: () => call<Dashboard>('/api/dashboard'),
  workflows: () => call<Workflow[]>('/api/workflows'),
  requests: () => call<BusinessRequest[]>('/api/requests'),
  tasks: () => call<TaskItem[]>('/api/tasks'),
  audit: () => call<AuditEntry[]>('/api/audit'),
  createRequest: (payload: { customerName: string; email: string; amount: number }) =>
    call<BusinessRequest>('/api/requests', { method: 'POST', body: JSON.stringify(payload) }),
  createWorkflow: (payload: {
    name: string
    description: string
    conditionField: string
    conditionOperator: string
    conditionValue: string
    actionType: string
    taskTitle: string
  }) => call<Workflow>('/api/workflows', { method: 'POST', body: JSON.stringify(payload) }),
  toggleWorkflow: (id: string) => call<Workflow>(`/api/workflows/${id}/toggle`, { method: 'PATCH' }),
  completeTask: (id: string) => call<TaskItem>(`/api/tasks/${id}/complete`, { method: 'PATCH' })
}
