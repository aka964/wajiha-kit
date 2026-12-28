import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { Skeleton } from '@/components/ui/skeleton';

interface FormDialogBodyProps {
  /** The record being edited is on its way. */
  isLoading: boolean;
  loadFailed: boolean;
  children: ReactNode;
}

/** The fields of a form dialog in two columns, or what stands in for them until the record is there. */
export function FormDialogBody({
  isLoading,
  loadFailed,
  children,
}: FormDialogBodyProps) {
  const { t } = useTranslation();
  if (isLoading) {
    return (
      <div
        className="grid gap-3 sm:grid-cols-2"
        aria-busy="true"
        aria-label={t('common.loading')}
      >
        {Array.from({ length: 6 }, (_, i) => (
          <Skeleton key={i} className="h-16 w-full" />
        ))}
      </div>
    );
  }
  if (loadFailed) {
    return (
      <p role="alert" className="text-b2 text-danger">
        {t('common.loadError')}
      </p>
    );
  }
  return (
    <div className="grid items-start gap-3 sm:grid-cols-2">{children}</div>
  );
}
