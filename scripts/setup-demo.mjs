import { randomBytes } from 'node:crypto'
import { writeFileSync } from 'node:fs'

const secret = () => randomBytes(24).toString('hex')
const settings = [
  `DB_OWNER_PASSWORD=${secret()}`,
  `APP_DB_PASSWORD=${secret()}`,
  `DEMO_ADMIN_PASSWORD=Aa1!${secret()}`,
]
try {
  writeFileSync(new URL('../.env', import.meta.url), settings.join('\n') + '\n', { flag: 'wx', mode: 0o600 })
  console.log('Created .env. Use admin@lexora.example and the local DEMO_ADMIN_PASSWORD to sign in.')
} catch (error) {
  if (error.code !== 'EEXIST') throw error
  console.log('Using the existing .env.')
}
