<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useManifestStore } from './stores/manifest'
import { currentLabId, setLabId } from './api/client'
import ManifestWorklist from './components/ManifestWorklist.vue'
import ManifestDetail from './components/ManifestDetail.vue'
import ScanHistory from './components/ScanHistory.vue'

const store = useManifestStore()
const activeTab = ref<'checkin' | 'history'>('checkin')

onMounted(() => store.loadManifests())

function switchLab(event: Event) {
  const id = parseInt((event.target as HTMLSelectElement).value)
  setLabId(id)
  store.activeManifest = null
  store.auditLog = []
  store.loadManifests()
}

const auditCount = computed(() => store.auditLog.length)
</script>

<template>
  <div class="app">
    <!-- Top header bar -->
    <header class="app-header">
      <div class="header-left">
        <span class="logo">IPI</span>
        <span class="header-sep">|</span>
        <span class="header-tag">UAT</span>
        <span class="header-sep">|</span>
        <span class="header-info">Mode: <strong>Check-In</strong></span>
        <span class="header-sep">|</span>
        <span class="header-info">Location: <strong>Central Lab — Receiving</strong></span>
      </div>
      <div class="header-right">
        <!-- Lab switcher — for demo purposes; in production this comes from JWT -->
        <label class="lab-switch-label">Lab:</label>
        <select
          class="lab-switch"
          :value="currentLabId"
          @change="switchLab"
        >
          <option value="1">Riverside Lab</option>
          <option value="2">Northgate Derm</option>
        </select>
        <span class="user-badge">Lab Tech 1 <span class="user-initials">LT</span></span>
      </div>
    </header>

    <!-- Tab navigation -->
    <nav class="tab-bar">
      <button
        :class="['tab', activeTab === 'checkin' && 'tab--active']"
        @click="activeTab = 'checkin'"
      >Check-In</button>
      <button
        :class="['tab', activeTab === 'history' && 'tab--active']"
        @click="activeTab = 'history'"
      >
        Scan History
        <span v-if="auditCount > 0" class="tab-count">{{ auditCount }}</span>
      </button>
      <button class="tab">Manifests</button>
      <button class="tab">Discrepancies <span class="tab-count tab-count--warn">5</span></button>
    </nav>

    <!-- Two-panel layout -->
    <main class="layout">
      <ManifestWorklist />
      <ManifestDetail v-if="activeTab === 'checkin'" />
      <ScanHistory v-else-if="activeTab === 'history'" />
    </main>
  </div>
</template>

<style>
.app {
  display: flex;
  flex-direction: column;
  height: 100vh;
  overflow: hidden;
}

.app-header {
  background: var(--color-navy);
  color: #fff;
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0 16px;
  height: 42px;
  flex-shrink: 0;
}

.header-left,
.header-right {
  display: flex;
  align-items: center;
  gap: 10px;
}

.logo {
  font-size: 14px;
  font-weight: 800;
  letter-spacing: 0.05em;
  background: var(--color-teal);
  padding: 3px 8px;
  border-radius: 3px;
}

.header-sep {
  color: rgba(255, 255, 255, 0.3);
  font-size: 12px;
}

.header-tag {
  font-size: 11px;
  color: rgba(255, 255, 255, 0.7);
}

.header-info {
  font-size: 12px;
  color: rgba(255, 255, 255, 0.8);
}

.header-info strong {
  color: #fff;
}

.lab-switch-label {
  font-size: 11px;
  color: rgba(255, 255, 255, 0.7);
}

.lab-switch {
  background: rgba(255, 255, 255, 0.1);
  border: 1px solid rgba(255, 255, 255, 0.2);
  color: #fff;
  font-size: 11px;
  padding: 3px 6px;
  border-radius: 3px;
  cursor: pointer;
}

.lab-switch option {
  background: var(--color-navy);
  color: #fff;
}

.user-badge {
  display: flex;
  align-items: center;
  gap: 6px;
  font-size: 12px;
  color: #fff;
}

.user-initials {
  background: var(--color-teal);
  border-radius: 50%;
  width: 24px;
  height: 24px;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 10px;
  font-weight: 700;
}

.tab-bar {
  background: #fff;
  border-bottom: 1px solid var(--color-border);
  display: flex;
  padding: 0 16px;
  flex-shrink: 0;
}

.tab {
  padding: 10px 14px;
  font-size: 12px;
  font-weight: 500;
  background: none;
  color: var(--color-text-muted);
  border-bottom: 2px solid transparent;
  display: flex;
  align-items: center;
  gap: 5px;
  cursor: pointer;
}

.tab--active {
  color: var(--color-teal);
  border-bottom-color: var(--color-teal);
  font-weight: 600;
}

.tab-count {
  font-size: 10px;
  font-weight: 600;
  background: var(--color-panel-bg);
  color: var(--color-text-muted);
  padding: 1px 5px;
  border-radius: 8px;
}

.tab-count--warn {
  background: var(--color-amber-bg);
  color: var(--color-amber);
}

.layout {
  display: flex;
  flex: 1;
  overflow: hidden;
}
</style>
