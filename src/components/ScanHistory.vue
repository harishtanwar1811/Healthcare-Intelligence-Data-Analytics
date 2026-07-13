<script setup lang="ts">
import { useManifestStore } from '../stores/manifest'

const store = useManifestStore()

function formatDateTime(iso: string): string {
  const d = new Date(iso)
  return d.toLocaleString('en-US', {
    month: 'short',
    day: 'numeric',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
  })
}
</script>

<template>
  <section class="scan-history">
    <div v-if="!store.activeManifest" class="empty-state">
      <div class="empty-icon">&#128203;</div>
      <p>Select a manifest from the list to view its scan history.</p>
    </div>

    <template v-else>
      <div class="history-header">
        <div class="history-title">
          <h2>Scan History</h2>
          <span class="manifest-code">{{ store.activeManifest.code }}</span>
        </div>
        <span class="event-count">{{ store.auditLog.length }} event{{ store.auditLog.length !== 1 ? 's' : '' }}</span>
      </div>

      <div v-if="store.auditLoading" class="loading-row">Loading audit log&#8230;</div>

      <div v-else-if="store.auditLog.length === 0" class="empty-state">
        <div class="empty-icon">&#128203;</div>
        <p>No audit events yet for this manifest.</p>
      </div>

      <div v-else class="table-wrap">
        <table class="audit-table">
          <thead>
            <tr>
              <th>Action</th>
              <th>Specimen</th>
              <th>Performed By</th>
              <th>Time</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="ev in store.auditLog" :key="ev.id">
              <td>
                <span :class="['action-badge', `action-badge--${ev.action.toLowerCase()}`]">
                  {{ ev.action }}
                </span>
              </td>
              <td class="specimen-cell">{{ ev.specimenCode ?? '—' }}</td>
              <td>{{ ev.performedBy }}</td>
              <td class="time-cell">{{ formatDateTime(ev.occurredAt) }}</td>
            </tr>
          </tbody>
        </table>
      </div>
    </template>
  </section>
</template>

<style scoped>
.scan-history {
  flex: 1;
  display: flex;
  flex-direction: column;
  overflow: hidden;
  background: #fff;
}

.history-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 16px 20px 12px;
  border-bottom: 1px solid var(--color-border);
  flex-shrink: 0;
}

.history-title {
  display: flex;
  align-items: baseline;
  gap: 10px;
}

.history-title h2 {
  font-size: 15px;
  font-weight: 700;
  color: var(--color-navy);
  margin: 0;
}

.manifest-code {
  font-size: 12px;
  color: var(--color-text-muted);
  font-family: monospace;
}

.event-count {
  font-size: 12px;
  color: var(--color-text-muted);
  background: var(--color-panel-bg);
  padding: 3px 10px;
  border-radius: 10px;
  font-weight: 600;
}

.loading-row {
  padding: 24px 20px;
  color: var(--color-text-muted);
  font-size: 13px;
}

.empty-state {
  flex: 1;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 10px;
  color: var(--color-text-muted);
  font-size: 13px;
}

.empty-icon {
  font-size: 32px;
  opacity: 0.4;
}

.table-wrap {
  flex: 1;
  overflow-y: auto;
}

.audit-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 12px;
}

.audit-table thead tr {
  background: var(--color-panel-bg);
  border-bottom: 1px solid var(--color-border);
}

.audit-table th {
  text-align: left;
  padding: 8px 12px;
  font-size: 11px;
  font-weight: 600;
  color: var(--color-text-muted);
  text-transform: uppercase;
  letter-spacing: 0.04em;
}

.audit-table td {
  padding: 9px 12px;
  border-bottom: 1px solid var(--color-border);
  color: var(--color-navy);
}

.audit-table tbody tr:last-child td {
  border-bottom: none;
}

.specimen-cell {
  font-family: monospace;
  font-size: 11px;
}

.time-cell {
  color: var(--color-text-muted);
  white-space: nowrap;
}

.action-badge {
  display: inline-block;
  padding: 2px 8px;
  border-radius: 10px;
  font-size: 11px;
  font-weight: 600;
  text-transform: uppercase;
  letter-spacing: 0.03em;
}

.action-badge--receive {
  background: rgba(34, 160, 91, 0.12);
  color: var(--color-green);
}

.action-badge--flag {
  background: rgba(255, 139, 0, 0.12);
  color: var(--color-amber);
}

.action-badge--close {
  background: rgba(26, 46, 68, 0.1);
  color: var(--color-navy);
}
</style>
