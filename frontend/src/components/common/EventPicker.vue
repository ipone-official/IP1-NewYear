<template>
  <v-select
    :model-value="store.eventId"
    :items="store.events"
    item-title="eventName"
    item-value="eventId"
    density="compact"
    hide-details
    style="max-width: 320px; min-width: 220px"
    @update:model-value="store.select"
  >
    <template #item="{ props: p, item }">
      <v-list-item v-bind="p" :subtitle="`${siteText[item.raw.site]} · ${eventStatusText[item.raw.status]}`" />
    </template>
  </v-select>
</template>

<script setup>
import { useEventStore } from '@/stores/event'
import { siteText, eventStatusText } from '@/messages/th'
const store = useEventStore()
</script>
