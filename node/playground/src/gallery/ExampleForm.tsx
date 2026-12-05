import { zodResolver } from '@hookform/resolvers/zod';
import {
  Button,
  Checkbox,
  Form,
  FormControl,
  FormDescription,
  FormField,
  FormItem,
  FormLabel,
  FormMessage,
  Input,
  Label,
  RadioGroup,
  RadioGroupItem,
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
  Switch,
  toast,
} from '@marblestudio/ui';
import { useId } from 'react';
import { useForm } from 'react-hook-form';
import { useTranslation } from 'react-i18next';
import { contacts, type ExampleFormValues, exampleFormSchema, plans } from './exampleForm.schema';

/** A form with every kind of field, validated by zod: errors show on submit. */
export function ExampleForm() {
  const { t } = useTranslation();
  const contactLabel = useId();
  const form = useForm<ExampleFormValues>({
    resolver: zodResolver(exampleFormSchema(t)),
    defaultValues: { name: '', contact: 'email', newsletter: false },
  });

  return (
    <Form {...form}>
      <form
        noValidate
        className="grid w-full max-w-md gap-5"
        onSubmit={form.handleSubmit(() => toast.success(t('form.sent')))}
      >
        <FormField
          control={form.control}
          name="name"
          render={({ field }) => (
            <FormItem>
              <FormLabel>{t('form.name')}</FormLabel>
              <FormControl>
                <Input autoComplete="name" {...field} />
              </FormControl>
              <FormMessage />
            </FormItem>
          )}
        />
        <FormField
          control={form.control}
          name="plan"
          render={({ field }) => (
            <FormItem>
              <FormLabel>{t('form.plan')}</FormLabel>
              <Select onValueChange={field.onChange} value={field.value ?? ''}>
                <FormControl>
                  <SelectTrigger className="w-full">
                    <SelectValue placeholder={t('form.planPlaceholder')} />
                  </SelectTrigger>
                </FormControl>
                <SelectContent>
                  {plans.map((plan) => (
                    <SelectItem key={plan} value={plan}>
                      {t(`form.plans.${plan}`)}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
              <FormDescription>{t('form.planHelp')}</FormDescription>
              <FormMessage />
            </FormItem>
          )}
        />
        <FormField
          control={form.control}
          name="contact"
          render={({ field }) => (
            <FormItem>
              <FormLabel asChild>
                <span id={contactLabel}>{t('form.contact')}</span>
              </FormLabel>
              <FormControl>
                <RadioGroup
                  aria-labelledby={contactLabel}
                  onValueChange={field.onChange}
                  value={field.value}
                  className="flex gap-5"
                >
                  {contacts.map((contact) => (
                    <div key={contact} className="flex items-center gap-2">
                      <RadioGroupItem id={`${contactLabel}-${contact}`} value={contact} />
                      <Label htmlFor={`${contactLabel}-${contact}`} className="font-normal">
                        {t(`form.contacts.${contact}`)}
                      </Label>
                    </div>
                  ))}
                </RadioGroup>
              </FormControl>
              <FormMessage />
            </FormItem>
          )}
        />
        <FormField
          control={form.control}
          name="newsletter"
          render={({ field }) => (
            <FormItem className="flex items-center gap-3">
              <FormControl>
                <Switch checked={field.value} onCheckedChange={field.onChange} />
              </FormControl>
              <FormLabel>{t('form.newsletter')}</FormLabel>
            </FormItem>
          )}
        />
        <FormField
          control={form.control}
          name="terms"
          render={({ field }) => (
            <FormItem>
              <div className="flex items-center gap-3">
                <FormControl>
                  <Checkbox checked={field.value === true} onCheckedChange={field.onChange} />
                </FormControl>
                <FormLabel>{t('form.terms')}</FormLabel>
              </div>
              <FormMessage />
            </FormItem>
          )}
        />
        <div className="flex gap-2">
          <Button type="submit">{t('form.submit')}</Button>
          <Button type="button" variant="outline" onClick={() => form.reset()}>
            {t('form.reset')}
          </Button>
        </div>
      </form>
    </Form>
  );
}
