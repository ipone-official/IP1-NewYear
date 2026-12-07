<template>
  <div class="confetti" aria-hidden="true">
    <i v-for="p in pieces" :key="p.id" :style="p.style" />
  </div>
</template>

<script setup>
// โปรยกระดาษสีตอนเปิดผลรางวัล (เปลี่ยน key เพื่อเล่นใหม่)
const colors = ['#4cb4f5', '#ffc83d', '#1e7be6', '#ffe08a', '#9fd3fb']
const pieces = Array.from({ length: 90 }, (_, id) => ({
  id,
  style: {
    left: `${Math.random() * 100}%`,
    background: colors[id % colors.length],
    width: `${6 + Math.random() * 8}px`,
    height: `${10 + Math.random() * 12}px`,
    animationDelay: `${(Math.random() * 0.8).toFixed(2)}s`,
    animationDuration: `${(2.8 + Math.random() * 2).toFixed(2)}s`,
    '--x': `${(Math.random() * 200 - 100).toFixed(0)}px`,
    '--r': `${(Math.random() * 720 - 360).toFixed(0)}deg`
  }
}))
</script>

<style scoped>
.confetti { position: absolute; inset: 0; overflow: hidden; pointer-events: none; z-index: 2; }
.confetti i { position: absolute; top: -30px; border-radius: 2px; opacity: 0; animation: fall linear forwards; }
@keyframes fall {
  0% { opacity: 1; transform: translate(0, 0) rotate(0); }
  100% { opacity: .9; transform: translate(var(--x), 110vh) rotate(var(--r)); }
}
@media (prefers-reduced-motion: reduce) { .confetti { display: none; } }
</style>
