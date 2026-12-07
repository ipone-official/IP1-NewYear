<template>
  <div class="ny-sparkles" aria-hidden="true">
    <i v-for="s in dots" :key="s.id" :style="s.style" />
  </div>
</template>

<script setup>
// จุดแสงวิบวับแบบสุ่ม (ตกแต่งเท่านั้น)
const props = defineProps({ count: { type: Number, default: 40 } })
const dots = Array.from({ length: props.count }, (_, id) => ({
  id,
  style: {
    left: `${Math.random() * 100}%`,
    top: `${Math.random() * 100}%`,
    animationDelay: `${(Math.random() * 4).toFixed(2)}s`,
    animationDuration: `${(3 + Math.random() * 3).toFixed(2)}s`,
    transform: `scale(${(0.5 + Math.random()).toFixed(2)})`
  }
}))
</script>
