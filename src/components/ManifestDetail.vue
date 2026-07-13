<script setup lang="ts">
import { ref } from 'vue'
import { useManifestStore } from '../stores/manifest'
import SpecimenTable from './SpecimenTable.vue'

const store = useManifestStore()
const closeError = ref<string | null>(null)
const closing = ref(false)

const isClosed = (status: string) =>
  status === 'Closed' || status === 'ClosedWithDiscrepancy'

async function handleClose() {
  if (!store.activeManifest) return
  closing.value = true
  closeError.value = null
  closeError.value = await store.closeManifest()
  closing.value = false
}

function formatSentAt(iso: string): string {
  return new Date(iso).toLocaleString('en-GB', {
    day: 'numeric',
    month: 'long',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  })
}

function statusColor(status: string): string {
  if (status === 'Closed') return '#22a05b'
  if (status === 'ClosedWithDiscrepancy') return '#de350b'
  return '#1a7fa8'
}
</script>

<template>
  <!-- Empty state -->
  <section v-if="!store.activeManifest && !store.detailLoading" class="empty-state">
    <div class="empty-icon">📋</div>
    <p class="empty-title">No manifest selected</p>
    <p class="empty-sub">Select a manifest from the list to begin check-in.</p>
  </section>

  <!-- Loading state -->
  <section v-else-if="store.detailLoading" class="empty-state">
    <p class="empty-sub">Loading manifest...</p>
  </section>

  <!-- Error state -->
  <section v-else-if="store.error" class="empty-state">
    <p class="empty-title error">Error</p>
    <p class="empty-sub">{{ store.error }}</p>
  </section>

  <!-- Manifest detail -->
  <section v-else-if="store.activeManifest" class="detail">
    <!-- Manifest header -->
    <div class="manifest-header">
      <div class="manifest-header-left">
        <div class="manifest-title-row">
          <h2 class="manifest-code">{{ store.activeManifest.code }}</h2>
          <span class="fast-count-badge">Fast Count</span>
          <span
            class="status-indicator"
            :style="{ color: statusColor(store.activeManifest.status) }"
          >
            {{ store.activeManifest.status }}
          </span>
        </div>
        <p class="manifest-meta">
          From {{ store.activeManifest.clinicName }} — {{ store.activeManifest.bay }} ·
          Sent {{ formatSentAt(store.activeManifest.sentAt) }} ·
          {{ store.activeManifest.expectedCount }} specimens expected
        </p>
      </div>
      <div class="manifest-header-right">
        <button
          class="btn btn--outline"
          :disabled="isClosed(store.activeManifest.status)"
        >
          ⚑ Flag discrepancy
        </button>
        <button
          class="btn btn--primary"
          :disabled="store.activeManifest.pendingCount > 0 || isClosed(store.activeManifest.status) || closing"
          @click="handleClose"
        >
          {{ closing ? 'Closing...' : 'Mark Received &amp; Close' }}
        </button>
      </div>
    </div>

    <p v-if="closeError" class="close-error">{{ closeError }}</p>

    <!-- Stats row -->
    <div class="stats-row">
      <div class="stat-chip">
        <span class="stat-value">{{ store.activeManifest.expectedCount }}</span>
        <span class="stat-label">EXPECTED</span>
      </div>
      <div class="stat-chip">
        <span class="stat-value stat-value--teal">{{ store.activeManifest.receivedCount }}</span>
        <span class="stat-label">RECEIVED</span>
      </div>
      <div class="stat-chip">
        <span class="stat-value" :class="store.activeManifest.pendingCount > 0 ? 'stat-value--amber' : ''">
          {{ store.activeManifest.pendingCount }}
        </span>
        <span class="stat-label">PENDING</span>
      </div>
      <div class="stat-chip">
        <span class="stat-value" :class="store.activeManifest.flaggedCount > 0 ? 'stat-value--red' : ''">
          {{ store.activeManifest.flaggedCount }}
        </span>
        <span class="stat-label">FLAGGED</span>
      </div>
    </div>

    <!-- Specimens table -->
    <div class="specimens-section">
      <div class="specimens-header">
        <span class="specimens-title">Specimens on manifest</span>
        <span class="specimens-count">
          {{ store.activeManifest.receivedCount }} received
        </span>
      </div>

      <SpecimenTable
        :specimens="store.activeManifest.specimens"
        :manifest-closed="isClosed(store.activeManifest.status)"
      />
    </div>

    <!-- Ready to close -->
    <div v-if="store.activeManifest.pendingCount === 0 && !isClosed(store.activeManifest.status)" class="ready-banner">
      ✓ All specimens accounted for — ready to close.
    </div>
  </section>
</template>

<style scoped>
.empty-state {
  flex: 1;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 8px;
  color: var(--color-text-light);
  padding: 48px;
}

.empty-icon {
  font-size: 40px;
  margin-bottom: 8px;
}

.empty-title {
  font-size: 16px;
  font-weight: 600;
  color: var(--color-text-muted);
}

.empty-title.error {
  color: var(--color-red);
}

.empty-sub {
  font-size: 13px;
  color: var(--color-text-light);
}

.detail {
  flex: 1;
  display: flex;
  flex-direction: column;
  overflow: hidden;
}

.manifest-header {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  padding: 16px 20px;
  border-bottom: 1px solid var(--color-border);
  gap: 16px;
}

.manifest-header-left {
  min-width: 0;
}

.manifest-title-row {
  display: flex;
  align-items: center;
  gap: 10px;
  flex-wrap: wrap;
  margin-bottom: 4px;
}

.manifest-code {
  font-size: 18px;
  font-weight: 700;
  color: var(--color-navy);
}

.fast-count-badge {
  font-size: 10px;
  font-weight: 600;
  padding: 2px 8px;
  border-radius: 10px;
  background: #e6f0f7;
  color: var(--color-teal);
  border: 1px solid #c2dded;
}

.status-indicator {
  font-size: 11px;
  font-weight: 600;
}

.manifest-meta {
  font-size: 12px;
  color: var(--color-text-muted);
}

.manifest-header-right {
  display: flex;
  gap: 8px;
  align-items: center;
  flex-shrink: 0;
}

.btn {
  padding: 7px 14px;
  border-radius: 3px;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
  transition: background 0.15s;
}

.btn--outline {
  background: #fff;
  border: 1px solid var(--color-border);
  color: var(--color-text);
}

.btn--outline:hover:not(:disabled) {
  background: var(--color-panel-bg);
}

.btn--primary {
  background: var(--color-teal);
  color: #fff;
  border: none;
}

.btn--primary:hover:not(:disabled) {
  background: var(--color-teal-hover);
}

.btn:disabled {
  opacity: 0.45;
  cursor: not-allowed;
}

.close-error {
  background: var(--color-red-bg);
  color: var(--color-red);
  font-size: 12px;
  padding: 8px 20px;
  border-bottom: 1px solid #ffd2cc;
}

.stats-row {
  display: flex;
  padding: 12px 20px;
  gap: 40px;
  border-bottom: 1px solid var(--color-border);
}

.stat-chip {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 2px;
}

.stat-value {
  font-size: 28px;
  font-weight: 700;
  color: var(--color-text);
  line-height: 1.1;
}

.stat-value--teal { color: var(--color-teal); }
.stat-value--amber { color: var(--color-amber); }
.stat-value--red { color: var(--color-red); }

.stat-label {
  font-size: 10px;
  font-weight: 600;
  letter-spacing: 0.06em;
  color: var(--color-text-light);
}

.specimens-section {
  flex: 1;
  overflow-y: auto;
}

.specimens-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 10px 12px 6px;
}

.specimens-title {
  font-size: 12px;
  font-weight: 600;
  color: var(--color-text-muted);
}

.specimens-count {
  font-size: 11px;
  font-weight: 600;
  color: var(--color-teal);
}

.ready-banner {
  background: var(--color-green-bg);
  color: var(--color-green);
  font-size: 12px;
  font-weight: 600;
  padding: 10px 20px;
  border-top: 1px solid #b3f5d6;
}
</style>
