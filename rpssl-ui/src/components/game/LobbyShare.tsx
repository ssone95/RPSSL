import { useTranslation } from 'react-i18next'
import { QRCodeSVG } from 'qrcode.react'
import { useToast } from '../../contexts/ToastContext'
import { buildLobbyShareUrl } from '../../game/shareLinks'

type Props = {
  joinToken: string
}

export default function LobbyShare({ joinToken }: Props) {
  const { t } = useTranslation()
  const { showToast } = useToast()
  const joinUrl = buildLobbyShareUrl(joinToken)

  const handleCopy = () => {
    navigator.clipboard
      .writeText(joinUrl)
      .then(() => showToast(t('lobby.copied'), 'success'))
      .catch(() => {})
  }

  return (
    <div className="rounded-xl border border-slate-200 bg-white p-4 dark:border-slate-700 dark:bg-slate-800">
      <p className="mb-3 font-semibold text-slate-700 dark:text-slate-300">
        {t('lobby.shareLink')}
      </p>
      <div className="flex flex-col gap-4 sm:flex-row sm:items-start">
        <div className="flex flex-1 gap-2">
          <input
            type="text"
            readOnly
            value={joinUrl}
            className="flex-1 rounded-md border border-slate-300 bg-slate-50 px-3 py-2 text-sm text-slate-700 focus:outline-none dark:border-slate-600 dark:bg-slate-700 dark:text-slate-300"
          />
          <button
            type="button"
            onClick={handleCopy}
            className="rounded-md bg-indigo-600 px-4 py-2 text-sm font-semibold text-white transition hover:bg-indigo-500 focus:outline-none focus:ring-2 focus:ring-indigo-500 focus:ring-offset-2"
          >
            {t('lobby.copyLink')}
          </button>
        </div>
        <div className="flex-shrink-0">
          <QRCodeSVG value={joinUrl} size={160} />
        </div>
      </div>
    </div>
  )
}
