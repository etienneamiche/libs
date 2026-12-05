import { Slot } from 'radix-ui';
import * as React from 'react';
import {
  Controller,
  type ControllerProps,
  type FieldPath,
  type FieldValues,
  FormProvider,
  useFormContext,
  useFormState,
} from 'react-hook-form';
import { cn } from '../lib/cn.js';
import { Label } from './label.js';

/** The form state of react-hook-form, given to the fields below (`useForm()`'s result). */
export const Form = FormProvider;

type FormFieldContextValue = { name: string };

const FormFieldContext = React.createContext<FormFieldContextValue | null>(null);

/** A field of the form, wired to react-hook-form by its `name`. */
export function FormField<
  TFieldValues extends FieldValues = FieldValues,
  TName extends FieldPath<TFieldValues> = FieldPath<TFieldValues>,
>(props: ControllerProps<TFieldValues, TName>) {
  return (
    <FormFieldContext.Provider value={{ name: props.name }}>
      <Controller {...props} />
    </FormFieldContext.Provider>
  );
}

/** The parts an item renders, so that the control only points to those that exist. */
type FormParts = { label: boolean; description: boolean; message: boolean };

type FormItemContextValue = {
  id: string;
  parts: FormParts;
  setPart: (part: keyof FormParts, present: boolean) => void;
};

const FormItemContext = React.createContext<FormItemContextValue | null>(null);

/** The state of the current field and the ids that tie its label, control and messages. */
export function useFormField() {
  const fieldContext = React.use(FormFieldContext);
  const itemContext = React.use(FormItemContext);
  const { getFieldState } = useFormContext();
  if (!fieldContext || !itemContext) {
    throw new Error('useFormField must be used inside a FormField and a FormItem.');
  }
  const formState = useFormState({ name: fieldContext.name });
  const fieldState = getFieldState(fieldContext.name, formState);
  const { id, parts, setPart } = itemContext;
  return {
    id,
    parts,
    setPart,
    name: fieldContext.name,
    formItemId: `${id}-form-item`,
    formLabelId: `${id}-form-item-label`,
    formDescriptionId: `${id}-form-item-description`,
    formMessageId: `${id}-form-item-message`,
    ...fieldState,
  };
}

export function FormItem({ className, ...props }: React.ComponentProps<'div'>) {
  const id = React.useId();
  const [parts, setParts] = React.useState<FormParts>({
    label: false,
    description: false,
    message: false,
  });
  const setPart = React.useCallback((part: keyof FormParts, present: boolean) => {
    setParts((current) => (current[part] === present ? current : { ...current, [part]: present }));
  }, []);
  return (
    <FormItemContext.Provider value={{ id, parts, setPart }}>
      <div data-slot="form-item" className={cn('grid gap-2', className)} {...props} />
    </FormItemContext.Provider>
  );
}

/** Registers a part of the item while it is rendered. */
function usePart(part: keyof FormParts, present = true) {
  const { setPart } = useFormField();
  React.useEffect(() => {
    setPart(part, present);
    return () => setPart(part, false);
  }, [setPart, part, present]);
}

/** The field's label. It also names the control by `aria-labelledby`, for the controls that a
    `<label for>` cannot name, such as a RadioGroup. */
export function FormLabel({ className, ...props }: React.ComponentProps<typeof Label>) {
  const { error, formItemId, formLabelId } = useFormField();
  usePart('label');
  return (
    <Label
      id={formLabelId}
      data-slot="form-label"
      data-error={!!error}
      className={cn('data-[error=true]:text-destructive', className)}
      htmlFor={formItemId}
      {...props}
    />
  );
}

/** Wraps the control: gives it the field's id, and ties it to its description and message. It
    sets no `data-slot`, which would replace the control's own and lose the theme's rules. */
export function FormControl(props: React.ComponentProps<typeof Slot.Root>) {
  const { error, formItemId, formLabelId, formDescriptionId, formMessageId, parts } =
    useFormField();
  const describedBy = [
    parts.description && formDescriptionId,
    error && parts.message && formMessageId,
  ]
    .filter(Boolean)
    .join(' ');
  return (
    <Slot.Root
      id={formItemId}
      aria-labelledby={parts.label ? formLabelId : undefined}
      aria-describedby={describedBy || undefined}
      aria-invalid={!!error}
      {...props}
    />
  );
}

export function FormDescription({ className, ...props }: React.ComponentProps<'p'>) {
  const { formDescriptionId } = useFormField();
  usePart('description');
  return (
    <p
      data-slot="form-description"
      id={formDescriptionId}
      className={cn('text-muted-foreground text-sm', className)}
      {...props}
    />
  );
}

/** The field's error, or its children when there is none. The error message is the one the
    schema gives: translated by the app. */
export function FormMessage({ className, children, ...props }: React.ComponentProps<'p'>) {
  const { error, formMessageId } = useFormField();
  const body = error ? String(error.message ?? '') : children;
  usePart('message', Boolean(body));
  if (!body) return null;
  return (
    <p
      data-slot="form-message"
      id={formMessageId}
      className={cn('text-destructive text-sm', className)}
      {...props}
    >
      {body}
    </p>
  );
}
