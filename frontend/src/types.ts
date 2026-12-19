export type Dashboard = {
  workflows: number
  activeWorkflows: number
  requests: number
  openTasks: number
  auditEvents: number
}

export type Workflow = {
  id: string
  name: string
  description: string
  isActive: boolean
  conditionField: string
  conditionOperator: string
  conditionValue: string
  actionType: string
}

export type BusinessRequest = {
  id: string
  customerName: string
  email: string
  amount: number
  status: string
  createdAtUtc: string
}

export type TaskItem = {
  id: string
  requestId: string
  workflowId: string
  title: string
  status: string
  createdAtUtc: string
}

export type AuditEntry = {
  id: string
  stage: string
  message: string
  success: boolean
  createdAtUtc: string
}
