<template>
  <header class="ny-head">
    <div class="min-w-0">
      <h1 class="ny-head-title">{{ title }}</h1>
      <div v-if="sub || $slots.sub" class="ny-head-sub"><slot name="sub">{{ sub }}</slot></div>
    </div>
    <div v-if="$slots.default" class="ny-head-actions"><slot /></div>
  </header>
</template>

<script setup>
// หัวหน้าแอดมิน: ชื่อหน้า + คำอธิบาย + ปุ่มด้านขวา
defineProps({ title: String, sub: String })
</script>
