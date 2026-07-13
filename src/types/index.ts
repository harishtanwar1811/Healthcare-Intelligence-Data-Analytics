export type ManifestStatus = 'Open' | 'Closed' | 'ClosedWithDiscrepancy'
export type SpecimenStatus = 'Pending' | 'Received' | 'Flagged'

export interface ManifestSummary {
  id: number
  code: string
  clinicName: string
  bay: string
  status: ManifestStatus
  sentAt: string
  expectedCount: number
  receivedCount: number
  pendingCount: number
  flaggedCount: number
}

export interface Specimen {
  id: number
  code: string
  patient: string
  site: string
  provider: string
  status: SpecimenStatus
  receivedAt: string | null
  receivedBy: string
}

export interface ManifestDetail extends ManifestSummary {
  specimens: Specimen[]
}

export interface AuditEvent {
  id: number
  action: 'Receive' | 'Flag' | 'Close'
  manifestCode: string
  specimenCode: string | null
  performedBy: string
  occurredAt: string
}
