<script setup lang="ts">
import { ref } from 'vue'
import type { Specimen } from '../types'
import StatusPill from './StatusPill.vue'
import { useManifestStore } from '../stores/manifest'

defineProps<{ specimens: Specimen[]; manifestClosed: boolean }>()

const store = useManifestStore()
const actionError = ref<string | null>(null)
const pendingId = ref<number | null>(null)

async function receive(specimenId: number) {
  pendingId.value = specimenId
  actionError.value = await store.receiveSpecimen(specimenId)
  pendingId.value = null
}

async function flag(specimenId: number) {
  pendingId.value = specimenId
  actionError.value = await store.flagSpecimen(specimenId)
  pendingId.value = null
}

function formatTime(iso: string | null): string {
  if (!iso) return '—'
  return new Date(iso).toLocaleTimeString('en-GB', { hour: '2-digit', minute: '2-digit' })
}
</script>

<template>
  <div>
    <p v-if="actionError" class="action-error">{{ actionError }}</p>

    <table class="specimen-table">
      <thead>
        <tr>
          <th>STATUS</th>
          <th>SPECIMEN ID</th>
          <th>PATIENT</th>
          <th>SITE</th>
          <th>PROVIDER</th>
          <th>RECEIVED BY</th>
          <th>AT</th>
          <th></th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="s in specimens" :key="s.id">
          <td><StatusPill :status="s.status" /></td>
          <td class="code">{{ s.code }}</td>
          <td>{{ s.patient }}</td>
          <td>{{ s.site }}</td>
          <td>{{ s.provider }}</td>
          <td>{{ s.receivedBy || '—' }}</td>
          <td>{{ formatTime(s.receivedAt) }}</td>
          <td class="actions">
            <button
              class="action-btn action-btn--receive"
              title="Mark Received"
              :disabled="s.status !== 'Pending' || manifestClosed || pendingId === s.id"
              @click="receive(s.id)"
            >✓</button>
            <button
              class="action-btn action-btn--flag"
              title="Flag as Missing"
              :disabled="s.status !== 'Pending' || manifestClosed || pendingId === s.id"
              @click="flag(s.id)"
            >P</button>
          </td>
        </tr>
      </tbody>
    </table>
  </div>
</template>

<style scoped>
.action-error {
  color: var(--color-red);
  padding: 6px 8px;
  font-size: 12px;
}

.specimen-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 12px;
}

.specimen-table th {
  text-align: left;
  padding: 6px 12px;
  color: var(--color-text-light);
  font-size: 10px;
  font-weight: 600;
  letter-spacing: 0.05em;
  border-bottom: 1px solid var(--color-border);
  white-space: nowrap;
}

.specimen-table td {
  padding: 8px 12px;
  border-bottom: 1px solid var(--color-border);
  vertical-align: middle;
}

.specimen-table tr:last-child td {
  border-bottom: none;
}

.specimen-table tr:hover td {
  background: #f8f9fa;
}

.code {
  font-weight: 500;
  color: var(--color-teal);
  font-size: 11px;
}

.actions {
  display: flex;
  gap: 4px;
  justify-content: flex-end;
}

.action-btn {
  width: 24px;
  height: 24px;
  border-radius: 3px;
  font-size: 11px;
  font-weight: 700;
  display: flex;
  align-items: center;
  justify-content: center;
  transition: background 0.15s;
}

.action-btn--receive {
  background: var(--color-green-bg);
  color: var(--color-green);
}

.action-btn--receive:hover:not(:disabled) {
  background: var(--color-green);
  color: #fff;
}

.action-btn--flag {
  background: var(--color-amber-bg);
  color: var(--color-amber);
}

.action-btn--flag:hover:not(:disabled) {
  background: var(--color-amber);
  color: #fff;
}

.action-btn:disabled {
  opacity: 0.3;
  cursor: not-allowed;
}
</style>
