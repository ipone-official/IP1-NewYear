<template>
  <div class="ny-ticket pa-4" :class="[{ claimed: item.status === 'CLAIMED' }, `t-${item.prizeType}`]">
    <div class="d-flex align-center ga-3">
      <v-avatar :color="typeColor[item.prizeType]" size="44" variant="tonal">
        <v-icon>{{ typeIcon[item.prizeType] }}</v-icon>
      </v-avatar>
      <div class="flex-grow-1" style="min-width:0">
        <div class="text-caption text-medium-emphasis">{{ prizeTypeText[item.prizeType] }}<span v-if="showEvent"> · {{ item.eventName }}</span></div>
        <div class="text-subtitle-1 font-weight-bold text-truncate">{{ item.prizeName }}</div>
      </div>
      <v-chip :color="drawStatusColor[item.status]" size="small" variant="flat">{{ drawStatusText[item.status] }}</v-chip>
    </div>
    <div v-if="item.status === 'CLAIMED'" class="text-caption text-medium-emphasis mt-2">รับเมื่อ {{ fmtDateTime(item.claimedAt) }}</div>
    <template v-else-if="item.claimToken">
      <v-btn v-if="!open" class="mt-3" block variant="tonal" color="primary" prepend-icon="mdi-qrcode" @click="open = true">แสดง QR รับของ</v-btn>
      <div v-else class="d-flex flex-column align-center mt-3">
        <QrImage :value="item.claimToken" :size="200" :dark="qrDark" />
        <div class="text-caption mt-2 text-center">ยื่น QR นี้ที่จุดแจกของรางวัล</div>
        <v-btn size="small" variant="text" class="mt-1" @click="open = false">ซ่อน</v-btn>
      </div>
    </template>
  </div>
</template>

<script setup>
import { ref } from 'vue'
import QrImage from './QrImage.vue'
import { prizeTypeText, drawStatusText, drawStatusColor } from '@/messages/th'
import { fmtDateTime } from '@/utils/format'
import { qrDark } from '@/theme'

defineProps({ item: Object, showEvent: Boolean })
const open = ref(false)
const typeIcon = { GIFT: 'mdi-gift-outline', LUCKY: 'mdi-ticket-confirmation-outline', GRAND: 'mdi-trophy' }
const typeColor = { GIFT: 'sky', LUCKY: 'primary', GRAND: 'amber-darken-1' }
</script>

<style scoped>
.claimed { opacity: .72; }
.ny-ticket { border-left: 4px solid var(--ny-primary); }
.t-GIFT { border-left-color: var(--ny-sky); }
.t-GRAND { border-left-color: var(--ny-champagne); background: linear-gradient(100deg, #fffaf0 0%, #fff 45%); }
</style>
