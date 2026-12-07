// เสียงตอบรับตอนสแกน: ok = เสียงสูงสั้น, warn = สองจังหวะ, error = เสียงต่ำ
let ctx = null
export function beep(kind = 'ok') {
  try {
    ctx = ctx || new (window.AudioContext || window.webkitAudioContext)()
    const tones = { ok: [[880, 0.12]], warn: [[660, 0.1], [660, 0.1]], error: [[220, 0.35]] }[kind]
    let t = ctx.currentTime
    for (const [f, d] of tones) {
      const o = ctx.createOscillator(); const g = ctx.createGain()
      o.frequency.value = f; o.connect(g); g.connect(ctx.destination)
      g.gain.setValueAtTime(0.2, t); g.gain.exponentialRampToValueAtTime(0.001, t + d)
      o.start(t); o.stop(t + d); t += d + 0.06
    }
  } catch { /* ignore */ }
}
