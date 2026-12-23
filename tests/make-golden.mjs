// Draws frames with chatcn's original TypeScript, for tests/Golden.cs to compare the C# port with.
// Needs reference/ (see tests/README.md). Run: node --experimental-strip-types tests/make-golden.mjs
import { readFileSync, writeFileSync, mkdirSync } from "node:fs"
mkdirSync("tests/out", { recursive: true })
const tsx = readFileSync("reference/pixel-weather.tsx", "utf8")
const cut = (a, b) => tsx.slice(tsx.indexOf(a), tsx.indexOf(b))
writeFileSync("tests/out/overlay.ts", `import * as L from "../../reference/chatcn-pixel-weather.ts"
const { CH, CW, DEGREE, DEGREE_W, DIGIT_H, DIGIT_W, DIGITS, K, nightAt, SH, screen } = L
type PixelWeatherDay = L.PixelWeatherDay
const clamp = (v: number, a = 0, b = 1) => Math.min(b, Math.max(a, v))
const lerp = (a: number, b: number, t: number) => a + (b - a) * t
${cut("const TICK0 =", "const AXIS =")}
${cut("function drawTemperature(", "/** The hours as bars")}
${cut("function drawStrip(", "/** Turns a length")}
export { drawTemperature, drawStrip }
`)
const L = await import("../reference/chatcn-pixel-weather.ts")
const O = await import("./out/overlay.ts")
const KINDS = ["clear", "partly-cloudy", "cloudy", "rain", "storm", "snow", "wind", "fog"]
const wave = (lo, hi) => Array.from({ length: 25 }, (_, i) => Math.round((lo + (hi - lo) * (0.5 - 0.5 * Math.cos(((i - 4) / 24) * 2 * Math.PI))) * 10) / 10)
const days = []
KINDS.forEach((k, n) => days.push({ name: k, unit: "C", rise: 6, set: 20 + 2 / 60, temps: wave(n * 3 - 12, n * 4 + 2), kinds: Array(25).fill(n), power: Array(25).fill(-1) }))
let a = 7
const rnd = () => (a = (a * 48271) % 2147483647) / 2147483647
for (let q = 0; q < 6; q++) {
  let k = 0, p = -1
  const kinds = [], power = []
  for (let i = 0; i < 25; i++) { if (rnd() < 0.35) { k = Math.floor(rnd() * 8); p = rnd() < 0.3 ? -1 : Math.round(rnd() * 100) / 100 } kinds.push(k); power.push(p) }
  days.push({ name: "mixed" + q, unit: q % 2 ? "F" : "C", rise: 5 + q * 0.7, set: 16.5 + q * 1.1, temps: wave(q * 20 - 25, q * 22 - 5), kinds, power })
}
const hours = [0, 2.35, 4.9, 5.75, 6.4, 7, 8.62, 10.25, 12, 14.5, 16.8, 18.15, 19.3, 20.02, 20.9, 22.4, 23.95]
const lines = [], chunks = []
const num = (...v) => chunks.push(Buffer.from(new Float64Array(v).buffer))
let frames = 0
for (const d of days) {
  lines.push([d.name, d.unit, d.rise, d.set, d.temps.join(","), d.kinds.join(","), d.power.join(",")].join("|"))
  const day = L.createDay(d.temps.map((temp, i) => ({ temp, condition: KINDS[d.kinds[i]], ...(d.power[i] >= 0 ? { intensity: d.power[i] } : {}) })), { sunrise: d.rise, sunset: d.set, unit: d.unit })
  const scene = L.createScene()
  for (const h of hours)
    for (const [t, rainT, flash, press, since] of [[0, 0, 0, 0, 1e9], [3 + 1 / 12, 3 + 1 / 12, 0, 0, 1e9], [3 + 1 / 12, 3.125, 0, 1, 1e9], [61.5, 61.5, 0.9, 0.3, 200]]) {
      const P = L.paletteAt(day, h)
      scene.render(day, P, { h, t, rainT, flash, bolt: flash > 0 })
      O.drawTemperature(scene.idx, press === 1 ? day.temp(h) : Math.round(day.temp(h)))
      O.drawStrip(scene.idx, day, h, { press, since, waiting: false })
      chunks.push(Buffer.from(scene.idx))
      num(P.wave, ...P.a.flat(), ...P.b.flat(), ...P.mix.flat(), ...P.tone)
      const s = Buffer.alloc(32); s.write(L.conditionLabel(day, h, 12)); chunks.push(s)
      frames++
    }
}
writeFileSync("tests/out/days.txt", lines.join("\n"))
writeFileSync("tests/out/hours.txt", hours.join("\n"))
writeFileSync("tests/out/golden.bin", Buffer.concat(chunks))
console.log(frames, "frames from", days.length, "days")
