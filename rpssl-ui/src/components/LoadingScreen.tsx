import { useTranslation } from 'react-i18next'

type LoadingScreenProps = {
  message?: string
}

export function LoadingScreen({ message }: LoadingScreenProps) {
  const { t } = useTranslation()
  return (
    <section className="flex items-center justify-center py-24">
      <p className="text-slate-600 dark:text-slate-300">{message ?? t('common.loading')}</p>
    </section>
  )
}
