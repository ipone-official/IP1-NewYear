<template>
  <div :class="['ny-loader', { overlay }]" role="status" aria-live="polite">
    <!-- บัตรเข้างาน + ลูกแก้ว: ต้นขั้วมีเลนส์กระจก สีฟ้า-เหลืองหมุนอยู่ข้างหลัง ตัวบัตรมีแสงวิ่ง -->
    <div class="pass">
      <div class="p-main">
        <b /><b class="short" /><b class="tiny" />
        <div class="p-shine" />
      </div>
      <div class="p-stub">
        <div class="p-orb">
          <div class="swirl" />
          <div class="lens"><v-icon size="20" color="primary">mdi-qrcode</v-icon></div>
        </div>
      </div>
    </div>
    <div v-if="text" class="label">{{ text }}</div>
  </div>
</template>

<script setup>
defineProps({ text: String, overlay: Boolean })
</script>

<style scoped>
.ny-loader { display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 16px; }
.ny-loader.overlay { position: fixed; inset: 0; z-index: 3000; background: rgba(243, 248, 255, .45);
  -webkit-backdrop-filter: blur(18px) saturate(160%); backdrop-filter: blur(18px) saturate(160%); animation: fade .3s ease; }
.label { font-size: 14px; font-weight: 600; color: var(--ny-muted); animation: breathe 2.2s ease-in-out infinite; }
@keyframes fade { from { opacity: 0; } }
@keyframes breathe { 50% { opacity: .55; } }

.pass { position: relative; display: flex; width: 232px; height: 88px; animation: float 3.2s ease-in-out infinite;
  filter: drop-shadow(0 16px 26px rgba(30, 90, 170, .22)); }
.p-main { position: relative; flex: 1; overflow: hidden; display: flex; flex-direction: column; justify-content: center; gap: 8px; padding: 0 18px;
  background: rgba(255, 255, 255, .92); border: 1px solid rgba(30, 90, 170, .08); border-right: 0; border-radius: 18px 0 0 18px;
  -webkit-backdrop-filter: blur(16px); backdrop-filter: blur(16px);
  /* รอยเจาะครึ่งวงกลมที่รอยปรุ: เจาะทะลุจริงด้วย mask */
  -webkit-mask: radial-gradient(circle 9px at 100% 0, #0000 97%, #000) top / 100% 51% no-repeat, radial-gradient(circle 9px at 100% 100%, #0000 97%, #000) bottom / 100% 51% no-repeat;
  mask: radial-gradient(circle 9px at 100% 0, #0000 97%, #000) top / 100% 51% no-repeat, radial-gradient(circle 9px at 100% 100%, #0000 97%, #000) bottom / 100% 51% no-repeat; }
.p-main b { display: block; height: 8px; width: 86%; border-radius: 4px; background: #dfeafb; }
.p-main b.short { width: 60%; }
.p-main b.tiny { width: 34%; background: #ffe7a3; }
.p-shine { position: absolute; inset: 0; transform: translateX(-100%); animation: sweep 1.6s ease-in-out infinite;
  background: linear-gradient(105deg, transparent 30%, rgba(255, 255, 255, .95) 50%, transparent 68%); }
.p-stub { position: relative; width: 84px; display: grid; place-items: center; border-radius: 0 18px 18px 0;
  background: #fff6d9; border: 1px solid rgba(217, 154, 0, .2); border-left: 2px dashed rgba(217, 154, 0, .4);
  -webkit-mask: radial-gradient(circle 9px at 0 0, #0000 97%, #000) top / 100% 51% no-repeat, radial-gradient(circle 9px at 0 100%, #0000 97%, #000) bottom / 100% 51% no-repeat;
  mask: radial-gradient(circle 9px at 0 0, #0000 97%, #000) top / 100% 51% no-repeat, radial-gradient(circle 9px at 0 100%, #0000 97%, #000) bottom / 100% 51% no-repeat; }
.p-orb { position: relative; width: 48px; height: 48px; display: grid; place-items: center; }
.swirl { position: absolute; inset: -3px; border-radius: 50%; filter: blur(5px); will-change: transform;
  background: conic-gradient(from 0deg, #1e7be6, #4cb4f5, #ffc83d, #7cc6ff, #1e7be6); animation: spin 1.6s linear infinite; }
.lens { position: relative; width: 40px; height: 40px; border-radius: 50%; display: grid; place-items: center;
  background: radial-gradient(circle at 30% 25%, rgba(255, 255, 255, .95), rgba(255, 255, 255, .6) 55%, rgba(255, 255, 255, .45));
  -webkit-backdrop-filter: blur(8px); backdrop-filter: blur(8px); box-shadow: inset 0 1px 1px #fff, inset 0 -6px 12px rgba(30, 123, 230, .18); }
@keyframes spin { to { transform: rotate(360deg); } }
@keyframes float { 50% { transform: translateY(-4px) scale(1.03); } }
@keyframes sweep { to { transform: translateX(100%); } }

@media (prefers-reduced-motion: reduce) {
  .pass, .swirl, .label { animation-duration: 3s; }
  .p-shine { animation-duration: 2.4s; }
}
</style>
