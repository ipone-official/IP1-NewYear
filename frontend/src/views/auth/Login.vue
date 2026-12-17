<template>
  <v-main class="ny-hero ny-pattern">
    <div class="login-grid">
      <section class="intro d-none d-md-flex">
        <div class="ny-mark" style="width:56px;height:56px"><v-icon size="30">mdi-qrcode</v-icon></div>
        <div class="brand mt-8">I.P. One ปีใหม่ {{ year + 543 }}</div>
        <h1 class="display mt-3">งานปีใหม่<br />ของพวกเรา</h1>
        <p class="lead mt-5">ลงทะเบียนด้วย QR ดูของขวัญ และลุ้นรางวัลแบบสด ๆ ได้จากมือถือของคุณ</p>
        <div class="d-flex ga-6 mt-10 feats">
          <div><v-icon color="primary">mdi-qrcode-scan</v-icon><span>เช็คอินด้วย QR</span></div>
          <div><v-icon color="primary">mdi-gift-outline</v-icon><span>ของขวัญทุกคน</span></div>
          <div><v-icon color="sun-dark">mdi-trophy-outline</v-icon><span>ลุ้นรางวัลใหญ่</span></div>
        </div>
      </section>

      <section class="d-flex flex-column justify-center">
        <div class="text-center mb-6 d-md-none">
          <div class="ny-mark mx-auto mb-4" style="width:56px;height:56px"><v-icon size="30">mdi-qrcode</v-icon></div>
          <div class="brand">I.P. One ปีใหม่ {{ year + 543 }}</div>
          <h1 class="text-h5 font-weight-bold mt-1">ลงทะเบียนงานปีใหม่</h1>
        </div>

        <v-card class="pa-6 pa-sm-8 login-card" rounded="xl">
          <div class="text-h6 font-weight-bold">เข้าสู่ระบบ</div>
          <div class="text-body-2 text-muted mb-6">{{ isAccount ? 'บัญชีเจ้าหน้าที่: ใส่รหัสผ่านของบัญชี' : 'ใช้รหัสพนักงาน กับเลขบัตรประชาชนหรือเบอร์โทรที่ให้ไว้กับ HR' }}</div>
          <v-form @submit.prevent="submit">
            <v-text-field v-model="username" label="รหัสพนักงาน" placeholder="เช่น 003796" prepend-inner-icon="mdi-badge-account-outline" autocomplete="username"
              autocapitalize="off" spellcheck="false" autofocus class="mb-4" />
            <v-text-field v-model="password" :label="isAccount ? 'รหัสผ่าน' : 'เลขบัตรประชาชน หรือเบอร์โทร'"
              :hint="isAccount ? '' : 'เลข 13 หลัก หรือเบอร์มือถือ 10 หลัก ไม่ต้องใส่ขีด'" persistent-hint
              :inputmode="isAccount ? 'text' : 'numeric'" prepend-inner-icon="mdi-lock-outline" :type="show ? 'text' : 'password'"
              :append-inner-icon="show ? 'mdi-eye-off-outline' : 'mdi-eye-outline'" autocomplete="current-password" class="mb-5"
              @click:append-inner="show = !show" />
            <v-alert v-if="error" type="error" variant="tonal" density="compact" class="mb-4">{{ error }}</v-alert>
            <v-btn type="submit" color="primary" size="x-large" block :loading="loading" :disabled="!username || !password">เข้าสู่ระบบ</v-btn>
          </v-form>
          <div class="hint mt-6">
            <v-icon size="18" color="primary">mdi-information-outline</v-icon>
            <span>เข้าไม่ได้? เปิดลิงก์บัตรที่ส่งไปทางอีเมลหรือ SMS ติดต่อ HR เพื่อตรวจข้อมูล หรือแจ้งเจ้าหน้าที่หน้างานให้เช็คอินด้วยชื่อ</span>
          </div>

          <template v-if="devLogin">
            <v-divider class="my-5" />
            <div class="text-caption text-muted mb-2">โหมดทดสอบ (เฉพาะเครื่องพัฒนา): ใส่รหัสพนักงาน</div>
            <div class="d-flex ga-2">
              <v-text-field v-model="devUser" density="compact" placeholder="เช่น 003796" />
              <v-btn variant="tonal" color="primary" :disabled="!devUser" @click="dev">เข้า</v-btn>
            </div>
          </template>
        </v-card>
      </section>
    </div>
  </v-main>
</template>

<script setup>
import { ref, onMounted, computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { authService } from '@/services/api'

const auth = useAuthStore()
const route = useRoute()
const router = useRouter()
const year = new Date().getMonth() >= 9 ? new Date().getFullYear() + 1 : new Date().getFullYear()
const username = ref('')
// ชื่อผู้ใช้ขึ้นต้นด้วยตัวอักษร = บัญชีเจ้าหน้าที่ (รหัสผ่านเป็นตัวอักษรได้)
const isAccount = computed(() => /^\s*[a-z]/i.test(username.value))
const password = ref('')
const show = ref(false)
const loading = ref(false)
const error = ref('')
const devLogin = ref(false)
const devUser = ref('')

onMounted(async () => {
  try { devLogin.value = (await authService.config()).data.devLogin } catch { /* ignore */ }
})

const go = () => router.replace(route.query.r || auth.home).catch(() => {})

async function submit() {
  loading.value = true
  error.value = ''
  try { await auth.login(username.value, password.value); go() }
  catch (e) { error.value = e.message } finally { loading.value = false }
}

async function dev() {
  try { await auth.loginDev(devUser.value); go() } catch (e) { error.value = e.message }
}
</script>

<style scoped>
.login-grid {
  position: relative; z-index: 1;
  min-height: 100vh; max-width: 1120px; margin: 0 auto; padding: 48px 20px;
  display: grid; grid-template-columns: 1fr; gap: 48px; align-items: center;
}
@media (min-width: 960px) { .login-grid { grid-template-columns: 1.1fr .9fr; padding: 48px 40px; } }
.login-card { max-width: 440px; width: 100%; margin: 0 auto; box-shadow: 0 30px 70px -30px rgba(30, 90, 170, .45) !important; border: 1px solid var(--ny-line) !important; }
.intro { flex-direction: column; }
.brand { display: inline-flex; align-self: flex-start; font-size: 14px; font-weight: 700; color: #7a5600; background: var(--ny-sun-soft); border: 1px solid rgba(217, 154, 0, .3); padding: 4px 14px; border-radius: 99px; }
.d-md-none .brand { align-self: center; }
.display { font-family: var(--ny-font-head); font-size: clamp(48px, 5.6vw, 76px); line-height: 1.05; font-weight: 800; letter-spacing: -0.035em; color: var(--ny-ink); }
.lead { font-size: 18px; line-height: 1.7; color: var(--ny-muted); max-width: 30ch; }
.feats > div { display: flex; align-items: center; gap: 8px; font-size: 14px; opacity: .9; }
.hint { display: flex; gap: 8px; align-items: flex-start; font-size: 13px; line-height: 1.6; color: var(--ny-muted); background: var(--ny-ice); padding: 12px 14px; border-radius: 12px; }
</style>
