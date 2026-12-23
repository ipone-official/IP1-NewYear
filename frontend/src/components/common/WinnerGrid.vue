<template>
  <!-- การ์ดผู้โชคดีบนจอใหญ่ (จอสุ่ม + เวทีจับรางวัล) คนเดียว = การ์ดใหญ่ -->
  <div class="winners" :class="{ single: winners.length === 1, many: winners.length > 12 }">
    <div v-for="(w, i) in winners" :key="w.drawId" class="winner" :class="{ void: voided.has(w.drawId) }" :style="{ animationDelay: i * 0.08 + 's' }">
      <div class="name" v-fit>{{ w.fullName }}</div>
      <div class="dept">{{ codeDept(w.empCode, w.department) }}</div>
      <slot name="action" :winner="w" />
    </div>
  </div>
</template>

<script setup>
import { codeDept } from '@/utils/format'
import { vFit } from '@/utils/fit'
defineProps({ winners: { type: Array, required: true }, voided: { type: Set, required: true } })
</script>

<style scoped>
.winners { display: grid; grid-template-columns: repeat(auto-fit, minmax(min(300px, 100%), 1fr)); gap: 18px; width: 100%; max-width: 1600px; }
.winners.many { max-height: 62vh; overflow-y: auto; padding: 4px; }
.winners.single { grid-template-columns: minmax(0, 1fr); max-width: min(1400px, 88vw); }
.winners.single .winner { padding: 32px 48px 28px; text-align: center; }
.winners.single .name { font-size: clamp(56px, 6.5vw, 120px); }
.winners.single .dept { font-size: 22px; margin-top: 6px; }
.winner { min-width: 0; position: relative; z-index: 3; background: #fff; color: var(--ny-navy); border-radius: 22px; padding: 20px 26px; border-top: 5px solid var(--ny-champagne); box-shadow: 0 24px 50px -24px rgba(30, 90, 170, .45); border-left: 1px solid var(--ny-line); border-right: 1px solid var(--ny-line); border-bottom: 1px solid var(--ny-line); animation: pop .5s both; }
.winner.void .name, .winner.void .dept { opacity: .35; text-decoration: line-through; }
/* padding/margin: เผื่อที่ให้สระบน/ล่างและวรรณยุกต์ไทย ไม่ให้ overflow ตัด */
.name { white-space: nowrap; overflow: hidden; font-family: var(--ny-font-head); font-size: 30px; font-weight: 700; line-height: 1.2; padding-block: .3em; margin-block: -.3em -.08em; }
.dept { font-size: 16px; color: var(--ny-muted); }
@keyframes pop { from { transform: scale(.85); } to { transform: none; } }
</style>
