<script setup lang="ts">
import type { SpecimenStatus } from '../types'

const props = defineProps<{ status: SpecimenStatus }>()
</script>

<template>
  <span :class="['pill', `pill--${props.status.toLowerCase()}`]">
    <span class="pill-icon">
      <template v-if="props.status === 'Received'">✓</template>
      <template v-else-if="props.status === 'Flagged'">!</template>
      <template v-else>·</template>
    </span>
    {{ props.status }}
  </span>
</template>

<style scoped>
.pill {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  padding: 2px 8px;
  border-radius: 3px;
  font-size: 11px;
  font-weight: 600;
  white-space: nowrap;
}

.pill-icon {
  font-weight: 700;
}

.pill--received {
  color: var(--color-green);
  background: var(--color-green-bg);
}

.pill--pending {
  color: var(--color-amber);
  background: var(--color-amber-bg);
}

.pill--flagged {
  color: var(--color-red);
  background: var(--color-red-bg);
}
</style>
