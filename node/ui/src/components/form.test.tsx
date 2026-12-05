import { render, screen } from '@testing-library/react';
import { userEvent } from '@testing-library/user-event';
import { useForm } from 'react-hook-form';
import { describe, expect, it, vi } from 'vitest';
import { Button } from './button.js';
import { Checkbox } from './checkbox.js';
import {
  Form,
  FormControl,
  FormDescription,
  FormField,
  FormItem,
  FormLabel,
  FormMessage,
} from './form.js';
import { Input } from './input.js';

type Values = { email: string; terms: boolean };

function Example({ onValid }: { onValid: (values: Values) => void }) {
  const form = useForm<Values>({ defaultValues: { email: '', terms: false } });
  return (
    <Form {...form}>
      <form onSubmit={form.handleSubmit(onValid)}>
        <FormField
          control={form.control}
          name="email"
          rules={{ required: 'Enter your email.' }}
          render={({ field }) => (
            <FormItem>
              <FormLabel>Email</FormLabel>
              <FormControl>
                <Input {...field} />
              </FormControl>
              <FormDescription>Used for receipts.</FormDescription>
              <FormMessage />
            </FormItem>
          )}
        />
        <FormField
          control={form.control}
          name="terms"
          rules={{ validate: (value) => value || 'Accept the terms.' }}
          render={({ field }) => (
            <FormItem>
              <FormControl>
                <Checkbox checked={field.value} onCheckedChange={field.onChange} />
              </FormControl>
              <FormLabel>I accept the terms</FormLabel>
              <FormMessage />
            </FormItem>
          )}
        />
        <Button type="submit">Send</Button>
      </form>
    </Form>
  );
}

describe('Form', () => {
  it('names each control by its label and describes it', () => {
    render(<Example onValid={vi.fn()} />);
    const email = screen.getByRole('textbox', { name: 'Email' });
    expect(email).toHaveAccessibleDescription('Used for receipts.');
    expect(email).toHaveAttribute('aria-invalid', 'false');
    expect(screen.getByRole('checkbox', { name: 'I accept the terms' })).not.toBeChecked();
  });

  it('points only to the descriptions and messages that exist', () => {
    render(<Example onValid={vi.fn()} />);
    expect(screen.getByRole('checkbox', { name: 'I accept the terms' })).not.toHaveAttribute(
      'aria-describedby',
    );
  });

  it("leaves each control its own data-slot, which the themes' rules target", () => {
    render(<Example onValid={vi.fn()} />);
    expect(screen.getByRole('textbox', { name: 'Email' })).toHaveAttribute('data-slot', 'input');
    expect(screen.getByRole('checkbox', { name: 'I accept the terms' })).toHaveAttribute(
      'data-slot',
      'checkbox',
    );
  });

  it('ties each error to its control, and submits once the fields are valid', async () => {
    const user = userEvent.setup();
    const onValid = vi.fn();
    render(<Example onValid={onValid} />);
    await user.click(screen.getByRole('button', { name: 'Send' }));

    const email = screen.getByRole('textbox', { name: 'Email' });
    expect(email).toHaveAttribute('aria-invalid', 'true');
    expect(email).toHaveAccessibleDescription('Used for receipts. Enter your email.');
    expect(
      screen.getByRole('checkbox', { name: 'I accept the terms' }),
    ).toHaveAccessibleDescription('Accept the terms.');
    expect(onValid).not.toHaveBeenCalled();

    await user.type(email, 'ada@example.com');
    await user.click(screen.getByRole('checkbox', { name: 'I accept the terms' }));
    await user.click(screen.getByRole('button', { name: 'Send' }));
    expect(onValid).toHaveBeenCalledWith(
      { email: 'ada@example.com', terms: true },
      expect.anything(),
    );
    expect(screen.queryByText('Enter your email.')).not.toBeInTheDocument();
  });
});
