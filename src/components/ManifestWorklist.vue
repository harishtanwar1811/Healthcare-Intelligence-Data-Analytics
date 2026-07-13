<script setup lang="ts">
import { ref, computed } from 'vue'
import { useManifestStore } from '../stores/manifest'

const store = useManifestStore()
const search = ref('')

const filtered = computed(() =>
  store.manifests.filter(
    (m) =>
      !search.value ||
      m.code.toLowerCase().includes(search.value.toLowerCase()) ||
      m.clinicName.toLowerCase().includes(search.value.toLowerCase())
  )
)

function selectManifest(id: number) {
  store.loadManifest(id)
}

function statusLabel(status: string, pendingCount: number, flaggedCount: number): string {
  if (status === 'Closed') return 'Received'
  if (status === 'ClosedWithDiscrepancy') return `${flaggedCount} discrepancy`
  if (pendingCount === 0) return 'Ready'
  return 'In transit'
}

function statusClass(status: string, pendingCount: number): string {
  if (status === 'Closed') return 'badge--green'
  if (status === 'ClosedWithDiscrepancy') return 'badge--red'
  if (pendingCount === 0) return 'badge--teal'
  return 'badge--amber'
}

function formatDate(iso: string): string {
  return new Date(iso).toLocaleDateString('en-GB', {
    day: '2-digit',
    month: 'short',
  })
}
</script>

<template>
  <aside class="worklist">
    <div class="section">
      <div class="section-title-row">
        <span class="section-title">Verification workflow</span>
        <span class="lab-setting">LAB SETTING</span>
      </div>
      <div class="mode-buttons">
        <button class="mode-btn active">Fast Count</button>
        <button class="mode-btn">Full Scan</button>
      </div>
    </div>

    <div class="section">
      <div class="section-label">FIND MANIFEST</div>
      <div class="search-wrap">
        <span class="search-icon">≡</span>
        <input
          v-model="search"
          class="search-input"
          placeholder="Scan or search manifest..."
        />
      </div>
    </div>

    <div class="section">
      <div class="section-label">VERIFY &amp; RECEIVE</div>
      <div class="counter-row">
        <span class="counter-label">Total bottles counted by lab tech</span>
        <div class="counter">
          <button class="counter-btn">−</button>
          <span class="counter-val">{{ store.activeManifest?.expectedCount ?? '—' }}</span>
          <button class="counter-btn">+</button>
        </div>
      </div>
      <p v-if="store.activeManifest && store.activeManifest.pendingCount === 0" class="ready-msg">
        Matches {{ store.activeManifest.expectedCount }} expected — ready to close.
      </p>
    </div>

    <div class="section section--manifests">
      <div class="section-label">RECENT MANIFESTS</div>

      <div v-if="store.loading" class="placeholder">Loading...</div>
      <div v-else-if="filtered.length === 0" class="placeholder">No manifests found.</div>

      <div
        v-for="m in filtered"
        :key="m.id"
        :class="['manifest-card', { 'manifest-card--active': store.activeManifest?.id === m.id }]"
        @click="selectManifest(m.id)"
      >
        <div class="manifest-card-top">
          <span class="manifest-code">{{ m.code }}</span>
          <span class="manifest-count">{{ m.receivedCount }} / {{ m.expectedCount }} received</span>
        </div>
        <div class="manifest-card-bottom">
          <span class="manifest-clinic">{{ m.clinicName }} — {{ m.bay }}</span>
          <span :class="['status-badge', statusClass(m.status, m.pendingCount)]">
            {{ statusLabel(m.status, m.pendingCount, m.flaggedCount) }}
          </span>
        </div>
      </div>

      <button class="view-all-btn">View all manifests &rsaquo;</button>
    </div>
  </aside>
</template>

<style scoped>
.worklist {
  width: 280px;
  min-width: 280px;
  background: var(--color-panel-bg);
  border-right: 1px solid var(--color-border);
  display: flex;
  flex-direction: column;
  overflow-y: auto;
}

.section {
  padding: 12px 14px;
  border-bottom: 1px solid var(--color-border);
}

.section--manifests {
  flex: 1;
  border-bottom: none;
}

.section-title-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 8px;
}

.section-title {
  font-size: 11px;
  font-weight: 600;
  color: var(--color-text);
}

.lab-setting {
  font-size: 9px;
  font-weight: 600;
  color: var(--color-teal);
  letter-spacing: 0.04em;
}

.mode-buttons {
  display: flex;
  gap: 0;
  border: 1px solid var(--color-border);
  border-radius: 3px;
  overflow: hidden;
}

.mode-btn {
  flex: 1;
  padding: 5px 0;
  font-size: 11px;
  font-weight: 500;
  background: #fff;
  color: var(--color-text-muted);
  border: none;
  cursor: pointer;
}

.mode-btn.active {
  background: var(--color-navy);
  color: #fff;
}

.section-label {
  font-size: 10px;
  font-weight: 600;
  letter-spacing: 0.06em;
  color: var(--color-text-light);
  margin-bottom: 8px;
}

.search-wrap {
  display: flex;
  align-items: center;
  gap: 6px;
  border: 1px solid var(--color-border);
  border-radius: 3px;
  padding: 5px 8px;
  background: #fff;
}

.search-icon {
  color: var(--color-text-light);
  font-size: 14px;
}

.search-input {
  flex: 1;
  border: none;
  font-size: 12px;
  color: var(--color-text);
  background: transparent;
}

.search-input::placeholder {
  color: var(--color-text-light);
}

.counter-label {
  display: block;
  font-size: 11px;
  color: var(--color-text-muted);
  margin-bottom: 6px;
}

.counter-row {
  display: flex;
  flex-direction: column;
}

.counter {
  display: flex;
  align-items: center;
  gap: 12px;
}

.counter-btn {
  width: 24px;
  height: 24px;
  border-radius: 3px;
  background: #fff;
  border: 1px solid var(--color-border);
  font-size: 16px;
  line-height: 1;
  display: flex;
  align-items: center;
  justify-content: center;
  color: var(--color-text);
}

.counter-val {
  font-size: 20px;
  font-weight: 700;
  min-width: 24px;
  text-align: center;
}

.ready-msg {
  margin-top: 6px;
  font-size: 11px;
  color: var(--color-green);
  font-weight: 500;
}

.placeholder {
  font-size: 12px;
  color: var(--color-text-light);
  padding: 8px 0;
}

.manifest-card {
  padding: 10px 0;
  border-bottom: 1px solid var(--color-border);
  cursor: pointer;
}

.manifest-card:hover {
  background: #ebecf0;
  margin: 0 -14px;
  padding: 10px 14px;
}

.manifest-card--active {
  background: #e4f0f6;
  margin: 0 -14px;
  padding: 10px 14px;
  border-left: 3px solid var(--color-teal);
}

.manifest-card-top {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 4px;
}

.manifest-code {
  font-size: 12px;
  font-weight: 600;
  color: var(--color-text);
}

.manifest-count {
  font-size: 11px;
  color: var(--color-text-muted);
}

.manifest-card-bottom {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.manifest-clinic {
  font-size: 11px;
  color: var(--color-text-muted);
}

.status-badge {
  font-size: 10px;
  font-weight: 600;
  padding: 2px 6px;
  border-radius: 3px;
}

.badge--green {
  background: var(--color-green-bg);
  color: var(--color-green);
}

.badge--amber {
  background: var(--color-amber-bg);
  color: var(--color-amber);
}

.badge--red {
  background: var(--color-red-bg);
  color: var(--color-red);
}

.badge--teal {
  background: #e6f4f9;
  color: var(--color-teal);
}

.view-all-btn {
  display: block;
  margin: 12px 0;
  font-size: 11px;
  color: var(--color-teal);
  background: none;
  cursor: pointer;
  text-decoration: none;
}
</style>
