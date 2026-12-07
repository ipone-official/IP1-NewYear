<template>
  <div>
    <h1 class="text-h5 font-weight-bold mb-1">สิทธิ์ผู้ใช้</h1>
    <div class="text-body-2 text-medium-emphasis mb-4">แอดมิน = ทำได้ทุกอย่าง · เจ้าหน้าที่ = สแกนเช็คอิน, แจกของ, ดูภาพรวม/จอใหญ่ (ใช้ชื่อผู้ใช้ AD)</div>
    <v-card class="pa-4 mb-4">
      <div class="d-flex flex-wrap ga-3">
        <v-text-field v-model="form.userName" label="ชื่อผู้ใช้ AD เช่น somchai.k" style="max-width:300px" />
        <v-select v-model="form.role" :items="roles" style="max-width:200px" />
        <v-btn color="primary" :disabled="!form.userName" :loading="busy" @click="save">เพิ่ม / เปลี่ยนสิทธิ์</v-btn>
      </div>
    </v-card>
    <v-card>
      <v-table>
        <thead><tr><th>ผู้ใช้</th><th>ชื่อ</th><th>สิทธิ์</th><th /></tr></thead>
        <tbody>
          <tr v-for="u in users" :key="u.userName">
            <td>{{ u.userName }}</td>
            <td>{{ u.fullName || '-' }} <span class="text-caption text-medium-emphasis">{{ u.department }}</span></td>
            <td><v-chip size="small" :color="u.role === 'ADMIN' ? 'primary' : 'sky'">{{ roleText[u.role] }}</v-chip></td>
            <td class="text-right"><v-btn icon="mdi-delete-outline" variant="text" size="small" color="error" :disabled="u.userName === auth.user?.userName" @click="remove(u)" /></td>
          </tr>
        </tbody>
      </v-table>
    </v-card>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { useAuthStore } from '@/stores/auth'
import { adminService } from '@/services/api'
import { swal } from '@/composables/useSwal'
import { useToast } from '@/composables/useToast'
import { roleText, msg } from '@/messages/th'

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
