import 'vuetify/styles'
import '@mdi/font/css/materialdesignicons.css'
import { createVuetify } from 'vuetify'
import { colors } from '@/theme'

// ช่องกรอก: แบบ filled มุมโค้ง ขอบฟ้าอ่อน (หน้าตาจริงอยู่ที่ global.css ส่วน "ช่องกรอก")
const field = { variant: 'filled', density: 'comfortable', hideDetails: 'auto', flat: true, color: 'primary' }

export default createVuetify({
  theme: {
    defaultTheme: 'light',
    themes: {
      light: {
        dark: false,
        colors: {
          primary: colors.primary,
          secondary: colors.secondary,
          success: colors.success,
          warning: colors.warning,
          error: colors.error,
          info: colors.info,
          surface: colors.surface,
          background: colors.background,
          navy: colors.navy,
          sky: colors.sky,
          champagne: colors.champagne,
          ice: colors.ice,
          sun: colors.sun,
          'sun-dark': colors.sunDark
        }
      }
    }
  },
  defaults: {
    VBtn: { rounded: 'pill', elevation: 0, style: 'text-transform:none;letter-spacing:0;font-weight:600' },
    VCard: { rounded: 'xl', elevation: 0 },
    VChip: { rounded: 'pill' },
    VTextField: field,
    VSelect: { ...field, menuProps: { contentClass: 'ny-menu' } },
    VAutocomplete: { ...field, menuProps: { contentClass: 'ny-menu' } },
    VCombobox: { ...field, menuProps: { contentClass: 'ny-menu' } },
    VTextarea: field,
    VFileInput: field,
    VDataTable: { hover: true },
    VDataTableServer: { hover: true },
    VCheckbox: { color: 'primary' },
    VCheckboxBtn: { color: 'primary' },
    VSwitch: { color: 'primary' }
  }
})
