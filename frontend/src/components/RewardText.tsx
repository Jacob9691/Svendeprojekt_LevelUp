import type { RewardPart } from '../utils/rewards'
import GameIcon from './GameIcon'

/** Viser en belønningsbesked (se utils/rewards.ts) med ikonerne foran de dele, der har et. */
export default function RewardText({ parts }: { parts: RewardPart[] }) {
  return (
    <>
      {parts.map((part, index) => (
        <span key={index}>
          {index > 0 && ' '}
          {part.icon && <GameIcon name={part.icon} className="me-1" />}
          {part.text}
        </span>
      ))}
    </>
  )
}
