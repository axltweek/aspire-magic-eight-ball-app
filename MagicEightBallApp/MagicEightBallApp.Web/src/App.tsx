import { useState } from 'react'
import './App.css'

type PredictionKind = 'Affirmative' | 'Neutral' | 'Negative'

interface Prediction {
  predictionKind: PredictionKind
  predictionText: string
}

const sleep = (ms: number) => new Promise((r) => setTimeout(r, ms))

export default function App() {
  const [prediction, setPrediction] = useState<Prediction | null>(null)
  const [asking, setAsking] = useState(false)
  const [shaking, setShaking] = useState(false)
  const [spun, setSpun] = useState(false) // rotate the "8" each ask (-> looks like infinity)

  async function ask() {
    if (asking) return
    setAsking(true)
    setShaking(true)
    setPrediction(null) // hide previous answer while shaking
    setSpun((s) => !s)

    try {
      const [res] = await Promise.all([
        fetch('/api/ask-magic-8-ball'),
        sleep(700),
      ])
      const data: Prediction = await res.json()
      setShaking(false)
      setPrediction(data)
    } catch {
      setShaking(false)
      setPrediction({
        predictionKind: 'Neutral',
        predictionText: 'The spirits are unreachable…',
      })
    } finally {
      setAsking(false)
    }
  }

  const kindClass = prediction
    ? `kind-${prediction.predictionKind.toLowerCase()}`
    : ''

  return (
    <main className="stage">
      <h1 className="title">Magic 8 Ball</h1>

      <div className={`ball${shaking ? ' shaking' : ''}`}>
        <div className="logo">
          <span className={`glyph${spun ? ' spun' : ''}`}>8</span>
        </div>

        <div className={`window ${prediction ? 'revealed' : ''} ${kindClass}`}>
          <div className="triangle">
            {/* SVG triangle so we can round the corners (clip-path can't) */}
            <svg
              className="tri-shape"
              viewBox="0 0 100 100"
              preserveAspectRatio="none"
              aria-hidden="true"
            >
              <defs>
                <linearGradient id="triGrad" x1="0" y1="0" x2="0.35" y2="1">
                  <stop offset="0" stopColor="#356ae0" />
                  <stop offset="0.6" stopColor="#16307e" />
                  <stop offset="1" stopColor="#0a1c52" />
                </linearGradient>
                <radialGradient id="triSheen" cx="0.5" cy="0.2" r="0.55">
                  <stop offset="0" stopColor="#ffffff" stopOpacity="0.5" />
                  <stop offset="0.55" stopColor="#ffffff" stopOpacity="0" />
                </radialGradient>
              </defs>
              <polygon
                points="13,23 87,23 50,83"
                fill="url(#triGrad)"
                stroke="url(#triGrad)"
                strokeWidth="5"
                strokeLinejoin="round"
              />
              <polygon points="13,23 87,23 50,83" fill="url(#triSheen)" />
            </svg>

            <span className="answer">
              {prediction ? prediction.predictionText : ''}
            </span>
          </div>
        </div>
      </div>

      <button className="ask" onClick={ask} disabled={asking}>
        {asking ? 'Shaking…' : 'Ask the ball'}
      </button>
    </main>
  )
}
