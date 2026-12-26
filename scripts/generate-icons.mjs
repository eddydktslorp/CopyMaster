import fs from 'node:fs/promises'
import path from 'node:path'
import { fileURLToPath } from 'node:url'
import pngToIco from 'png-to-ico'
import sharp from 'sharp'

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..')
const resources = path.join(root, 'resources')
const source = await fs.readFile(path.join(resources, 'icon.svg'))
const sizes = [16, 24, 32, 48, 64, 128, 256]

await sharp(source).resize(512, 512).png().toFile(path.join(resources, 'icon.png'))

const pngBuffers = await Promise.all(
  sizes.map((size) => sharp(source).resize(size, size).png().toBuffer())
)
const ico = await pngToIco(pngBuffers)
await fs.writeFile(path.join(resources, 'icon.ico'), ico)

console.log(`Iconos generados: icon.png y icon.ico (${sizes.join(', ')} px)`)
