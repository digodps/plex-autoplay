const { spawn } = require('child_process')

const child = spawn('npx', ['vite', 'build'], {
  cwd: '/Users/diegodepauladasilva/Documents/plex-autoplay/frontend',
  stdio: ['pipe', 'pipe', 'pipe']
})

let stdout = ''
let stderr = ''

child.stdout.on('data', (data) => {
  stdout += data.toString()
})

child.stderr.on('data', (data) => {
  stderr += data.toString()
})

child.on('close', (code) => {
  console.log('STDOUT:')
  console.log(stdout)
  console.log('STDERR:')
  console.log(stderr)
  console.log('Exit code:', code)
  process.exit(code)
})