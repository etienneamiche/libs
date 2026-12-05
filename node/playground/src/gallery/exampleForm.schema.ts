import type { TFunction } from 'i18next';
import { z } from 'zod';

export const plans = ['free', 'team', 'business'] as const;
export const contacts = ['email', 'phone'] as const;

/** The example form's rules, its messages translated. */
export function exampleFormSchema(t: TFunction) {
  return z.object({
    name: z.string().trim().min(2, t('form.nameError')),
    plan: z.enum(plans, { error: t('form.planError') }),
    contact: z.enum(contacts),
    newsletter: z.boolean(),
    terms: z.literal(true, { error: t('form.termsError') }),
  });
}

export type ExampleFormValues = z.input<ReturnType<typeof exampleFormSchema>>;
