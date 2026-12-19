import { FormEvent, useCallback, useEffect, useState } from 'react'
import { api } from './api'
import type { AuditEntry, BusinessRequest, Dashboard, TaskItem, Workflow } from './types'

const emptyDashboard: Dashboard = { workflows: 0, activeWorkflows: 0, requests: 0, openTasks: 0, auditEvents: 0 }

export default function App() {
  const [dashboard, setDashboard] = useState(emptyDashboard)
  const [workflows, setWorkflows] = useState<Workflow[]>([])
  const [requests, setRequests] = useState<BusinessRequest[]>([])
  const [tasks, setTasks] = useState<TaskItem[]>([])
  const [audit, setAudit] = useState<AuditEntry[]>([])
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  const load = useCallback(async () => {
    try {
      const [dashboardData, workflowData, requestData, taskData, auditData] = await Promise.all([
        api.dashboard(), api.workflows(), api.requests(), api.tasks(), api.audit()
      ])
      setDashboard(dashboardData)
      setWorkflows(workflowData)
      setRequests(requestData)
      setTasks(taskData)
      setAudit(auditData)
      setError('')
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not load FlowPilot data.')
    }
  }, [])

  useEffect(() => { void load() }, [load])

  async function submitRequest(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    setBusy(true)
    try {
      await api.createRequest({
        customerName: String(form.get('customerName')),
        email: String(form.get('email')),
        amount: Number(form.get('amount'))
      })
      event.currentTarget.reset()
      await new Promise(resolve => setTimeout(resolve, 700))
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not create request.')
    } finally {
      setBusy(false)
    }
  }

  async function submitWorkflow(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    setBusy(true)
    try {
      await api.createWorkflow({
        name: String(form.get('name')),
        description: String(form.get('description')),
        conditionField: 'amount',
        conditionOperator: 'greaterThan',
        conditionValue: String(form.get('threshold')),
        actionType: 'createTask',
        taskTitle: String(form.get('taskTitle'))
      })
      event.currentTarget.reset()
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not create workflow.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="brand-mark">FP</div>
        <div>
          <strong>FlowPilot</strong>
          <span>Automation Control Center</span>
        </div>
        <nav>
          <a href="#dashboard">Dashboard</a>
          <a href="#workflows">Workflows</a>
          <a href="#requests">Requests</a>
          <a href="#tasks">Tasks</a>
          <a href="#audit">Audit log</a>
        </nav>
        <div className="architecture-note">
          <span>Architecture</span>
          API → RabbitMQ → Worker → PostgreSQL
        </div>
      </aside>

      <main>
        <header className="topbar">
          <div>
            <p className="eyebrow">BUSINESS AUTOMATION PLATFORM</p>
            <h1>Run business rules without manual follow-up.</h1>
            <p className="subtitle">Event-driven .NET automation with background workers, auditability and a clear operational dashboard.</p>
          </div>
          <button className="refresh" onClick={() => void load()}>Refresh data</button>
        </header>

        {error && <div className="error">{error}</div>}

        <section id="dashboard" className="metric-grid">
          <Metric label="Active workflows" value={dashboard.activeWorkflows} detail={`${dashboard.workflows} total`} />
          <Metric label="Requests" value={dashboard.requests} detail="Received by API" />
          <Metric label="Open tasks" value={dashboard.openTasks} detail="Created by automations" />
          <Metric label="Audit events" value={dashboard.auditEvents} detail="Traceable decisions" />
        </section>

        <section className="two-column">
          <div id="requests" className="panel">
            <PanelHeading title="Trigger a request" text="Create an event and watch the worker evaluate your rules." />
            <form onSubmit={submitRequest} className="form-grid">
              <label>Customer<input name="customerName" placeholder="Northwind Ltd." required /></label>
              <label>Email<input name="email" type="email" placeholder="ops@northwind.test" required /></label>
              <label className="full">Amount<input name="amount" type="number" min="0" step="0.01" placeholder="7200" required /></label>
              <button disabled={busy} className="primary full">Create request</button>
            </form>
          </div>

          <div id="workflows" className="panel">
            <PanelHeading title="Build a workflow" text="This MVP creates a task when a request crosses a chosen amount." />
            <form onSubmit={submitWorkflow} className="form-grid">
              <label>Name<input name="name" placeholder="VIP approval" required /></label>
              <label>Threshold<input name="threshold" type="number" min="0" placeholder="5000" required /></label>
              <label className="full">Task title<input name="taskTitle" placeholder="Manager approval required" required /></label>
              <label className="full">Description<input name="description" placeholder="Creates a task for high-value requests." /></label>
              <button disabled={busy} className="primary full">Create automation</button>
            </form>
          </div>
        </section>

        <section className="panel" aria-labelledby="workflow-title">
          <PanelHeading title="Workflow registry" text="Rules are stored in PostgreSQL and evaluated asynchronously by the worker." />
          <div className="workflow-grid">
            {workflows.map(workflow => (
              <article className="workflow-card" key={workflow.id}>
                <div className="workflow-card-top">
                  <span className={workflow.isActive ? 'pill active' : 'pill'}>{workflow.isActive ? 'ACTIVE' : 'PAUSED'}</span>
                  <button className="link-button" onClick={async () => { await api.toggleWorkflow(workflow.id); await load() }}>
                    {workflow.isActive ? 'Pause' : 'Activate'}
                  </button>
                </div>
                <h3>{workflow.name}</h3>
                <p>{workflow.description}</p>
                <div className="rule-line"><b>WHEN</b> request.created</div>
                <div className="rule-line"><b>IF</b> {workflow.conditionField} {prettyOperator(workflow.conditionOperator)} {workflow.conditionValue}</div>
                <div className="rule-line"><b>THEN</b> {workflow.actionType}</div>
              </article>
            ))}
          </div>
        </section>

        <section className="two-column">
          <div className="panel">
            <PanelHeading title="Recent requests" text="Business events entering the automation pipeline." />
            <div className="table-wrap">
              <table>
                <thead><tr><th>Customer</th><th>Amount</th><th>Status</th></tr></thead>
                <tbody>{requests.slice(0, 8).map(item => (
                  <tr key={item.id}><td>{item.customerName}</td><td>{formatMoney(item.amount)}</td><td><span className="status">{item.status}</span></td></tr>
                ))}</tbody>
              </table>
            </div>
          </div>

          <div id="tasks" className="panel">
            <PanelHeading title="Automation tasks" text="Background actions generated by matching rules." />
            <div className="stack-list">
              {tasks.slice(0, 8).map(task => (
                <div className="task-row" key={task.id}>
                  <div><strong>{task.title}</strong><span>{new Date(task.createdAtUtc).toLocaleString()}</span></div>
                  {task.status === 'Open'
                    ? <button className="small-button" onClick={async () => { await api.completeTask(task.id); await load() }}>Complete</button>
                    : <span className="pill">DONE</span>}
                </div>
              ))}
              {tasks.length === 0 && <Empty text="No tasks yet. Try a request above 5,000." />}
            </div>
          </div>
        </section>

        <section id="audit" className="panel">
          <PanelHeading title="Audit log" text="Every important step is recorded so an automation can be explained later." />
          <div className="audit-list">
            {audit.slice(0, 12).map(entry => (
              <div className="audit-row" key={entry.id}>
                <span className={entry.success ? 'audit-dot success' : 'audit-dot'} />
                <div><strong>{entry.stage}</strong><p>{entry.message}</p></div>
                <time>{new Date(entry.createdAtUtc).toLocaleTimeString()}</time>
              </div>
            ))}
          </div>
        </section>
      </main>
    </div>
  )
}

function Metric({ label, value, detail }: { label: string; value: number; detail: string }) {
  return <article className="metric"><span>{label}</span><strong>{value}</strong><small>{detail}</small></article>
}

function PanelHeading({ title, text }: { title: string; text: string }) {
  return <div className="panel-heading"><h2>{title}</h2><p>{text}</p></div>
}

function Empty({ text }: { text: string }) {
  return <div className="empty">{text}</div>
}

function formatMoney(value: number) {
  return new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD', maximumFractionDigits: 0 }).format(value)
}

function prettyOperator(value: string) {
  return value.replace(/([A-Z])/g, ' $1').toLowerCase()
}
