import { useState } from 'react'

export default function App() {
  const [result, setResult] = useState<string>('(no answer yet)')
  async function ask() {
    const res = await fetch('/api/ask-magic-8-ball')
    setResult(JSON.stringify(await res.json(), null, 2))
  }
  return (
    <div style={{ fontFamily: 'system-ui', padding: 24 }}>
      <button onClick={ask}>Ask</button>
      <pre>{result}</pre>
    </div>
  )
}