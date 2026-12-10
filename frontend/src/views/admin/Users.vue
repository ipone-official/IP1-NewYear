<template>
  <div>
    <PageHead title="สิทธิ์ผู้ใช้" sub="แอดมินทำได้ทุกอย่าง ส่วนเจ้าหน้าที่สแกนเช็คอิน แจกของ และดูภาพรวม/จอใหญ่ได้" />

    <!-- บัญชีเจ้าหน้าที่: แยกจากรายชื่อพนักงาน -->
    <section class="ny-panel mb-3">
      <div class="ny-panel-title">
        <v-icon size="18" color="primary">mdi-badge-account-horizontal-outline</v-icon>บัญชีเจ้าหน้าที่
        <span class="ny-meta">{{ accounts.length }} บัญชี</span>
        <v-spacer />
        <v-btn color="primary" size="small" prepend-icon="mdi-plus" @click="openCreate">สร้างบัญชี</v-btn>
      </div>
      <div class="ny-meta mb-3">ไม่อยู่ในรายชื่อพนักงาน ไม่ได้สิทธิ์ลุ้นรางวัล เข้าระบบด้วยชื่อผู้ใช้ + รหัสผ่าน เหมาะกับเครื่องตู้และจุดสแกนหน้างาน</div>
      <div v-if="!accounts.length" class="ny-empty">ยังไม่มีบัญชีเจ้าหน้าที่</div>
      <ul class="ny-rows">
        <li v-for="u in accounts" :key="u.userName" class="ny-row" :class="u.role === 'ADMIN' ? 'tone-sky ny-st-admin' : 'tone-mint ny-st-staff'">
          <span class="ny-ava">{{ (u.fullName || u.userName).charAt(0).toUpperCase() }}</span>
          <span class="ny-who">
            <span class="ny-nm">{{ u.fullName || u.userName }}<span v-if="isMe(u)" class="ny-meta"> (คุณ)</span></span>
            <span class="ny-meta">ชื่อผู้ใช้ {{ u.userName }}</span>
          </span>
          <span class="ny-pill">{{ roleText[u.role] }}</span>
          <v-menu>
            <template #activator="{ props }"><v-btn v-bind="props" icon="mdi-dots-vertical" variant="text" size="small" title="จัดการ" /></template>
            <v-list density="compact">
              <v-list-item prepend-icon="mdi-form-textbox-password" title="ตั้งรหัสผ่านใหม่" @click="openPassword(u)" />
              <v-list-item :disabled="isMe(u)" prepend-icon="mdi-swap-horizontal" :title="u.role === 'ADMIN' ? 'เปลี่ยนเป็นเจ้าหน้าที่' : 'เปลี่ยนเป็นแอดมิน'" @click="toggleRole(u)" />
              <v-list-item :disabled="isMe(u)" prepend-icon="mdi-delete-outline" title="ลบบัญชี" base-color="error" @click="remove(u)" />
            </v-list>
          </v-menu>
        </li>
      </ul>
    </section>

    <!-- พนักงานที่ได้สิทธิ์: เข้าระบบแบบพนักงาน -->
    <section class="ny-panel">
      <div class="ny-panel-title">
        <v-icon size="18" color="primary">mdi-account-key-outline</v-icon>พนักงานที่ได้สิทธิ์
        <span class="ny-meta">{{ employees.length }} คน</span>
      </div>
      <div class="ny-meta mb-3">พนักงานที่อยู่ในรายชื่ออยู่แล้ว เข้าระบบด้วยรหัสพนักงานของตัวเอง แล้วจะเห็นเมนูหลังบ้านเพิ่ม</div>
      <div class="ny-filters mb-2">
        <v-text-field v-model="form.userName" label="รหัสพนักงาน เช่น 003796" inputmode="numeric" density="compact" hide-details class="ny-kw" @keyup.enter="form.userName && save()" />
        <v-btn-toggle v-model="form.role" mandatory color="primary" variant="outlined" divided density="compact">
          <v-btn v-for="r in roles" :key="r.value" :value="r.value">{{ r.title }}</v-btn>
        </v-btn-toggle>
        <v-btn color="primary" variant="tonal" :disabled="!form.userName" :loading="busy" @click="save">ให้สิทธิ์</v-btn>
      </div>
      <div v-if="!employees.length" class="ny-empty">ยังไม่มีพนักงานที่ได้สิทธิ์</div>
      <ul class="ny-rows">
        <li v-for="u in employees" :key="u.userName" class="ny-row" :class="u.role === 'ADMIN' ? 'tone-sky ny-st-admin' : 'tone-mint ny-st-staff'">
          <span class="ny-ava">{{ (u.fullName || u.userName).charAt(0).toUpperCase() }}</span>
          <span class="ny-who">
            <span class="ny-nm">{{ u.fullName || u.userName }}<span v-if="isMe(u)" class="ny-meta"> (คุณ)</span></span>
            <span class="ny-meta">{{ u.userName }}<span v-if="u.department"> · {{ u.department }}</span></span>
          </span>
          <span class="ny-pill">{{ roleText[u.role] }}</span>
          <v-btn icon="mdi-delete-outline" variant="text" size="small" color="error" title="ลบสิทธิ์" :disabled="isMe(u)" @click="remove(u)" />
        </li>
      </ul>
    </section>

    <!-- สร้างบัญชี -->
    <v-dialog v-model="create.show" max-width="460">
      <v-card class="pa-5">
        <div class="text-h6 mb-4">สร้างบัญชีเจ้าหน้าที่</div>
        <v-text-field v-model="create.fullName" label="ชื่อที่แสดง" placeholder="เช่น ตู้เช็คอิน ชั้น 1" class="mb-3" />
        <v-text-field v-model="create.userName" label="ชื่อผู้ใช้ (ภาษาอังกฤษ)" placeholder="เช่น kiosk1" hint="ขึ้นต้นด้วยตัวอักษร ยาว 3-30 ตัว ใช้ได้ a-z 0-9 . _ -" persistent-hint
          autocapitalize="off" autocomplete="off" spellcheck="false" class="mb-3" />
        <v-btn-toggle v-model="create.role" mandatory color="primary" variant="outlined" divided density="compact" class="mb-4">
          <v-btn v-for="r in roles" :key="r.value" :value="r.value">{{ r.title }}</v-btn>
        </v-btn-toggle>
        <PasswordField v-model="create.password" />
        <div class="d-flex justify-end ga-2 mt-5">
          <v-btn variant="text" @click="create.show = false">ยกเลิก</v-btn>
          <v-btn color="primary" :loading="busy" :disabled="!create.fullName || !create.userName || create.password.length < 8" @click="saveCreate">สร้างบัญชี</v-btn>
        </div>
      </v-card>
    </v-dialog>

    <!-- ตั้งรหัสผ่านใหม่ -->
    <v-dialog v-model="pwd.show" max-width="420">
      <v-card class="pa-5">
        <div class="text-h6">ตั้งรหัสผ่านใหม่</div>
        <div class="ny-meta mb-4">{{ pwd.fullName }} · {{ pwd.userName }}</div>
        <PasswordField v-model="pwd.password" />
        <div class="d-flex justify-end ga-2 mt-5">
          <v-btn variant="text" @click="pwd.show = false">ยกเลิก</v-btn>
          <v-btn color="primary" :loading="busy" :disabled="pwd.password.length < 8" @click="savePassword">บันทึกรหัสผ่าน</v-btn>
        </div>
      </v-card>
    </v-dialog>
  </div>
</template>

<script setup>
import { ref, reactive, computed, onMounted, h } from 'vue'
import { VTextField } from 'vuetify/components'
import { useAuthStore } from '@/stores/auth'
import { adminService } from '@/services/api'
import { swal } from '@/composables/useSwal'
import { useToast } from '@/composables/useToast'
import { roleText, msg } from '@/messages/th'
import PageHead from '@/components/common/PageHead.vue'

// ช่องรหัสผ่าน กดดูได้ มีปุ่มสุ่มรหัส
const PasswordField = {
  props: { modelValue: String },
  emits: ['update:modelValue'],
  setup(props, { emit }) {
    const show = ref(false)
    const gen = () => {
      const c = 'abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789'
      const a = crypto.getRandomValues(new Uint32Array(12))
      emit('update:modelValue', Array.from(a, n => c[n % c.length]).join(''))
      show.value = true
    }
    return () => h(VTextField, {
      modelValue: props.modelValue, 'onUpdate:modelValue': v => emit('update:modelValue', v),
      label: 'รหัสผ่าน', hint: 'อย่างน้อย 8 ตัว และต้องไม่มีชื่อผู้ใช้อยู่ข้างใน', persistentHint: true,
      type: show.value ? 'text' : 'password', autocomplete: 'new-password',
      appendInnerIcon: show.value ? 'mdi-eye-off-outline' : 'mdi-eye-outline', 'onClick:appendInner': () => { show.value = !show.value }
    }, { append: () => h('button', { type: 'button', class: 'gen', title: 'สุ่มรหัสผ่าน', onClick: gen }, 'สุ่ม') })
  }
}

const auth = useAuthStore()
const toast = useToast()
const users = ref([])
const busy = ref(false)
const form = reactive({ userName: '', role: 'STAFF' })
const create = reactive({ show: false, fullName: '', userName: '', role: 'STAFF', password: '' })
const pwd = reactive({ show: false, userName: '', fullName: '', password: '' })
const roles = Object.entries(roleText).map(([value, title]) => ({ value, title }))

const accounts = computed(() => users.value.filter(u => u.isAccount))
const employees = computed(() => users.value.filter(u => !u.isAccount))
const isMe = u => u.userName.toLowerCase() === (auth.user?.userName || '').toLowerCase()

const load = async () => { users.value = (await adminService.users()).data }

async function save() {
  busy.value = true
  try { await adminService.saveUser({ ...form }); form.userName = ''; toast.ok(msg.saved); await load() }
  catch (e) { toast.error(e) } finally { busy.value = false }
}

function openCreate() { Object.assign(create, { show: true, fullName: '', userName: '', role: 'STAFF', password: '' }) }
async function saveCreate() {
  busy.value = true
  try {
    const { fullName, userName, role, password } = create
    await adminService.createAccount({ fullName, userName, role, password })
    create.show = false; toast.ok('สร้างบัญชีแล้ว'); await load()
  } catch (e) { toast.error(e) } finally { busy.value = false }
}

function openPassword(u) { Object.assign(pwd, { show: true, userName: u.userName, fullName: u.fullName, password: '' }) }
async function savePassword() {
  busy.value = true
  try { await adminService.setPassword(pwd.userName, pwd.password); pwd.show = false; toast.ok('เปลี่ยนรหัสผ่านแล้ว') }
  catch (e) { toast.error(e) } finally { busy.value = false }
}

async function toggleRole(u) {
  try { await adminService.saveUser({ userName: u.userName, role: u.role === 'ADMIN' ? 'STAFF' : 'ADMIN' }); toast.ok(msg.saved); await load() }
  catch (e) { toast.error(e) }
}

async function remove(u) {
  const acc = u.isAccount
  if (!await swal.confirm({
    title: acc ? 'ลบบัญชีเจ้าหน้าที่?' : 'ลบสิทธิ์ผู้ใช้?',
    text: acc ? 'บัญชีนี้จะเข้าระบบไม่ได้อีก' : 'พนักงานคนนี้จะเข้าหน้าจัดการไม่ได้อีก (ยังเข้าหน้าบัตรของตัวเองได้ตามปกติ)',
    detail: `${u.fullName || ''} · ${u.userName}`, confirmText: acc ? 'ลบบัญชี' : 'ลบสิทธิ์', cancelText: 'ไม่ลบ', danger: true
  })) return
  try { await adminService.deleteUser(u.userName); await load() } catch (e) { toast.error(e) }
}

onMounted(() => load().catch(e => toast.error(e)))
</script>

<style scoped>
.ny-st-admin { --s: #1e7be6; --sbg: #e8f3ff; }
.ny-st-staff { --s: #0f9b8e; --sbg: #e3f7f3; }
:deep(.gen) { padding: 6px 12px; border-radius: 99px; background: var(--ny-ice); color: var(--ny-primary); font-weight: 700; font-size: 13px; }
</style>
