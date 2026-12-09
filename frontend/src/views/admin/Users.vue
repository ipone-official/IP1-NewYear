<template>
  <div>
    <PageHead title="สิทธิ์ผู้ใช้" sub="แอดมินทำได้ทุกอย่าง ส่วนเจ้าหน้าที่สแกนเช็คอิน แจกของ และดูภาพรวม/จอใหญ่ได้ ผู้ใช้ต้องอยู่ในหน้าพนักงานก่อน และเข้าระบบด้วยรหัสพนักงานของตัวเอง" />

    <section class="ny-panel mb-3">
      <div class="ny-panel-title"><v-icon size="18" color="primary">mdi-account-plus-outline</v-icon>เพิ่มหรือเปลี่ยนสิทธิ์</div>
      <div class="ny-filters">
        <v-text-field v-model="form.userName" label="รหัสพนักงาน เช่น 003796" inputmode="numeric" density="compact" hide-details class="ny-kw" @keyup.enter="form.userName && save()" />
        <v-btn-toggle v-model="form.role" mandatory color="primary" variant="outlined" divided density="compact">
          <v-btn v-for="r in roles" :key="r.value" :value="r.value">{{ r.title }}</v-btn>
        </v-btn-toggle>
        <v-btn color="primary" :disabled="!form.userName" :loading="busy" @click="save">บันทึกสิทธิ์</v-btn>
      </div>
    </section>

    <section class="ny-panel">
      <div class="ny-panel-title">ผู้มีสิทธิ์ <span class="ny-meta">{{ users.length }} คน</span></div>
      <div v-if="!users.length" class="ny-empty">ยังไม่มีผู้ใช้</div>
      <ul class="ny-rows">
        <li v-for="u in users" :key="u.userName" class="ny-row" :class="u.role === 'ADMIN' ? 'tone-sky ny-st-admin' : 'tone-mint ny-st-staff'">
          <span class="ny-ava">{{ (u.fullName || u.userName).charAt(0).toUpperCase() }}</span>
          <span class="ny-who">
            <span class="ny-nm">{{ u.fullName || u.userName }}<span v-if="u.userName === auth.user?.userName" class="ny-meta"> (คุณ)</span></span>
            <span class="ny-meta">{{ u.userName }}<span v-if="u.department"> · {{ u.department }}</span></span>
          </span>
          <span class="ny-pill">{{ roleText[u.role] }}</span>
          <v-btn icon="mdi-delete-outline" variant="text" size="small" color="error" title="ลบสิทธิ์" :disabled="u.userName === auth.user?.userName" @click="remove(u)" />
        </li>
      </ul>
    </section>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { useAuthStore } from '@/stores/auth'
import { adminService } from '@/services/api'
import { swal } from '@/composables/useSwal'
import { useToast } from '@/composables/useToast'
import { roleText, msg } from '@/messages/th'
import PageHead from '@/components/common/PageHead.vue'

const auth = useAuthStore()
const toast = useToast()
const users = ref([])
const busy = ref(false)
const form = reactive({ userName: '', role: 'STAFF' })
const roles = Object.entries(roleText).map(([value, title]) => ({ value, title }))

const load = async () => { users.value = (await adminService.users()).data }

async function save() {
  busy.value = true
  try { await adminService.saveUser({ ...form }); form.userName = ''; toast.ok(msg.saved); await load() }
  catch (e) { toast.error(e) } finally { busy.value = false }
}

async function remove(u) {
  if (!await swal.confirm({ title: 'ลบสิทธิ์ผู้ใช้?', text: 'ผู้ใช้นี้จะเข้าหน้าจัดการไม่ได้อีก', detail: u.userName, confirmText: 'ลบสิทธิ์', cancelText: 'ไม่ลบ', danger: true })) return
  try { await adminService.deleteUser(u.userName); await load() } catch (e) { toast.error(e) }
}

onMounted(() => load().catch(e => toast.error(e)))
</script>

<style scoped>
.ny-st-admin { --s: #1e7be6; --sbg: #e8f3ff; }
.ny-st-staff { --s: #0f9b8e; --sbg: #e3f7f3; }
</style>
