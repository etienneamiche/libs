import {
  Alert,
  AlertDescription,
  AlertTitle,
  AppearanceMenu,
  Badge,
  Button,
  Card,
  CardAction,
  CardContent,
  CardDescription,
  CardFooter,
  CardHeader,
  CardTitle,
  Checkbox,
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
  DropdownMenu,
  DropdownMenuCheckboxItem,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
  DropdownMenuSeparator,
  DropdownMenuShortcut,
  DropdownMenuSub,
  DropdownMenuSubContent,
  DropdownMenuSubTrigger,
  DropdownMenuTrigger,
  FeedbackButton,
  Input,
  Label,
  RadioGroup,
  RadioGroupItem,
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
  Separator,
  Skeleton,
  Switch,
  Textarea,
  type ThemeName,
  Tooltip,
  TooltipContent,
  TooltipTrigger,
  toast,
} from '@marblestudio/ui';
import { AlertCircleIcon, InfoIcon, PlusIcon, Trash2Icon } from 'lucide-react';
import { type ReactNode, useId, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { ExampleForm } from './ExampleForm';

const buttonVariants = ['default', 'secondary', 'destructive', 'outline', 'ghost', 'link'] as const;
const badgeVariants = ['default', 'secondary', 'destructive', 'outline'] as const;
const sizes = ['sm', 'default', 'lg'] as const;

function Section({ title, children }: { title: string; children: ReactNode }) {
  const id = useId();
  return (
    <section aria-labelledby={id} className="grid gap-3">
      <h2
        id={id}
        className="border-primary border-l-4 pl-2 font-mono font-semibold text-muted-foreground text-sm uppercase tracking-wide"
      >
        {title}
      </h2>
      <div className="flex flex-wrap items-start gap-3">{children}</div>
    </section>
  );
}

/** Every component of @marblestudio/ui, in its variants and states. */
export function Gallery({ theme }: { theme: ThemeName }) {
  const { t } = useTranslation();
  const ids = {
    name: useId(),
    email: useId(),
    emailError: useId(),
    comment: useId(),
    off: useId(),
    offSelect: useId(),
    offCheckbox: useId(),
    offRadio: useId(),
    offSwitch: useId(),
  };
  const [grid, setGrid] = useState(true);
  const [density, setDensity] = useState('compact');

  return (
    <div className="grid max-w-4xl gap-8">
      <Section title={t('gallery.buttons')}>
        <div className="grid gap-3">
          <div className="flex flex-wrap gap-2">
            {buttonVariants.map((variant) => (
              <Button key={variant} variant={variant}>
                {t(`gallery.variant.${variant}`)}
              </Button>
            ))}
          </div>
          <div className="flex flex-wrap items-center gap-2">
            {sizes.map((size) => (
              <Button key={size} size={size}>
                {t(`gallery.size.${size}`)}
              </Button>
            ))}
            <Button size="icon" aria-label={t('gallery.add')}>
              <PlusIcon aria-hidden="true" />
            </Button>
            <Button variant="destructive" size="sm">
              {t('gallery.variant.destructive')}
            </Button>
            <Button variant="destructive" size="icon" aria-label={t('gallery.delete')}>
              <Trash2Icon aria-hidden="true" />
            </Button>
            <Button disabled>{t('gallery.disabled')}</Button>
            <Button variant="outline" disabled>
              {t('gallery.disabled')}
            </Button>
          </div>
        </div>
      </Section>

      <Section title={t('gallery.badges')}>
        {badgeVariants.map((variant) => (
          <Badge key={variant} variant={variant}>
            {t(`gallery.variant.${variant}`)}
          </Badge>
        ))}
      </Section>

      <Section title={t('gallery.alerts')}>
        <Alert className="max-w-md">
          <InfoIcon aria-hidden="true" />
          <AlertTitle>{t('gallery.alertTitle')}</AlertTitle>
          <AlertDescription>{t('gallery.alertText')}</AlertDescription>
        </Alert>
        <Alert variant="destructive" className="max-w-md">
          <AlertCircleIcon aria-hidden="true" />
          <AlertTitle>{t('gallery.alertErrorTitle')}</AlertTitle>
          <AlertDescription>{t('gallery.alertErrorText')}</AlertDescription>
        </Alert>
      </Section>

      <Section title={t('gallery.card')}>
        <Card className="w-80">
          <CardHeader>
            <CardTitle>{t('gallery.cardTitle')}</CardTitle>
            <CardDescription>{t('gallery.cardDescription')}</CardDescription>
            <CardAction>
              <Button variant="link" size="sm">
                {t('gallery.cardAction')}
              </Button>
            </CardAction>
          </CardHeader>
          <CardContent>{t('gallery.cardContent')}</CardContent>
          <CardFooter className="gap-2">
            <Button size="sm">{t('gallery.variant.default')}</Button>
            <Button size="sm" variant="outline">
              {t('gallery.variant.outline')}
            </Button>
          </CardFooter>
        </Card>
      </Section>

      <Section title={t('gallery.fields')}>
        <div className="grid w-80 gap-4">
          <div className="grid gap-2">
            <Label htmlFor={ids.name}>{t('gallery.name')}</Label>
            <Input id={ids.name} placeholder={t('gallery.namePlaceholder')} />
          </div>
          <div className="grid gap-2">
            <Label htmlFor={ids.email}>{t('gallery.email')}</Label>
            <Input
              id={ids.email}
              type="email"
              defaultValue="ada@"
              aria-invalid
              aria-describedby={ids.emailError}
            />
            <p id={ids.emailError} className="text-destructive text-sm">
              {t('gallery.emailError')}
            </p>
          </div>
        </div>
        <div className="grid w-80 gap-4">
          <div className="grid gap-2">
            <Label htmlFor={ids.comment}>{t('gallery.comment')}</Label>
            <Textarea id={ids.comment} />
          </div>
          <div className="grid gap-2">
            <Label htmlFor={ids.off}>{t('gallery.disabledField')}</Label>
            <Input id={ids.off} disabled defaultValue={t('gallery.namePlaceholder')} />
          </div>
        </div>
        <div className="grid w-80 content-start gap-4">
          <div className="grid gap-2">
            <Label htmlFor={ids.offSelect}>{t('gallery.disabledSelect')}</Label>
            <Select disabled>
              <SelectTrigger id={ids.offSelect} className="w-full">
                <SelectValue placeholder={t('form.planPlaceholder')} />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="free">{t('form.plans.free')}</SelectItem>
              </SelectContent>
            </Select>
          </div>
          <div className="flex items-center gap-3">
            <Checkbox id={ids.offCheckbox} disabled defaultChecked />
            <Label htmlFor={ids.offCheckbox}>{t('gallery.disabledCheckbox')}</Label>
          </div>
          <RadioGroup disabled defaultValue="on" aria-label={t('gallery.disabledRadio')}>
            <div className="flex items-center gap-3">
              <RadioGroupItem id={ids.offRadio} value="on" />
              <Label htmlFor={ids.offRadio}>{t('gallery.disabledRadio')}</Label>
            </div>
          </RadioGroup>
          <div className="flex items-center gap-3">
            <Switch id={ids.offSwitch} disabled defaultChecked />
            <Label htmlFor={ids.offSwitch}>{t('gallery.disabledSwitch')}</Label>
          </div>
        </div>
      </Section>

      <Section title={t('gallery.form')}>
        <ExampleForm />
      </Section>

      <Section title={t('gallery.overlays')}>
        <Dialog>
          <DialogTrigger asChild>
            <Button variant="outline">{t('gallery.dialogOpen')}</Button>
          </DialogTrigger>
          <DialogContent closeLabel={t('gallery.close')}>
            <DialogHeader>
              <DialogTitle>{t('gallery.dialogTitle')}</DialogTitle>
              <DialogDescription>{t('gallery.dialogText')}</DialogDescription>
            </DialogHeader>
            <DialogFooter>
              <DialogClose asChild>
                <Button variant="outline">{t('gallery.cancel')}</Button>
              </DialogClose>
              <DialogClose asChild>
                <Button variant="destructive">{t('gallery.confirm')}</Button>
              </DialogClose>
            </DialogFooter>
          </DialogContent>
        </Dialog>

        <DropdownMenu>
          <DropdownMenuTrigger asChild>
            <Button variant="outline">{t('gallery.menuOpen')}</Button>
          </DropdownMenuTrigger>
          <DropdownMenuContent className="w-56">
            <DropdownMenuLabel>{t('gallery.menuLabel')}</DropdownMenuLabel>
            <DropdownMenuItem>{t('gallery.menuProfile')}</DropdownMenuItem>
            <DropdownMenuItem>
              {t('gallery.menuSettings')}
              <DropdownMenuShortcut>{t('gallery.menuShortcut')}</DropdownMenuShortcut>
            </DropdownMenuItem>
            <DropdownMenuSeparator />
            <DropdownMenuCheckboxItem checked={grid} onCheckedChange={setGrid}>
              {t('gallery.menuGrid')}
            </DropdownMenuCheckboxItem>
            <DropdownMenuLabel>{t('gallery.menuDensity')}</DropdownMenuLabel>
            <DropdownMenuRadioGroup value={density} onValueChange={setDensity}>
              <DropdownMenuRadioItem value="compact">
                {t('gallery.menuCompact')}
              </DropdownMenuRadioItem>
              <DropdownMenuRadioItem value="comfortable">
                {t('gallery.menuComfortable')}
              </DropdownMenuRadioItem>
            </DropdownMenuRadioGroup>
            <DropdownMenuSeparator />
            <DropdownMenuSub>
              <DropdownMenuSubTrigger>{t('gallery.menuMore')}</DropdownMenuSubTrigger>
              <DropdownMenuSubContent>
                <DropdownMenuItem>{t('gallery.menuExport')}</DropdownMenuItem>
              </DropdownMenuSubContent>
            </DropdownMenuSub>
            <DropdownMenuItem variant="destructive">{t('gallery.menuLogout')}</DropdownMenuItem>
          </DropdownMenuContent>
        </DropdownMenu>

        {/* A trigger that is not our Button: the theme must leave its focus outline alone. */}
        <DropdownMenu>
          <DropdownMenuTrigger className="rounded-md border border-input bg-background px-3 py-2 text-sm">
            {t('gallery.menuNative')}
          </DropdownMenuTrigger>
          <DropdownMenuContent>
            <DropdownMenuItem>{t('gallery.menuProfile')}</DropdownMenuItem>
            <DropdownMenuItem>{t('gallery.menuSettings')}</DropdownMenuItem>
          </DropdownMenuContent>
        </DropdownMenu>

        <Tooltip>
          <TooltipTrigger asChild>
            <Button variant="outline">{t('gallery.tooltipOpen')}</Button>
          </TooltipTrigger>
          <TooltipContent>{t('gallery.tooltipText')}</TooltipContent>
        </Tooltip>

        <Button variant="outline" onClick={() => toast(t('gallery.toastText'))}>
          {t('gallery.toastOpen')}
        </Button>
      </Section>

      <Section title={t('gallery.appearance')}>
        <AppearanceMenu
          theme={theme}
          label={t('gallery.appearanceLabel')}
          lightLabel={t('toolbar.mode.light')}
          darkLabel={t('toolbar.mode.dark')}
          systemLabel={t('toolbar.mode.system')}
        />
      </Section>

      <Section title={t('gallery.feedback')}>
        <FeedbackButton
          label={t('gallery.feedbackLabel')}
          unavailableReason={t('gallery.feedbackUnavailable')}
        />
        <FeedbackButton
          label={t('gallery.feedbackLabel')}
          unavailableReason={t('gallery.feedbackUnavailable')}
          onReport={() => toast(t('gallery.feedbackOpened'))}
        />
      </Section>

      <Section title={t('gallery.loading')}>
        <div className="flex items-center gap-3">
          <Skeleton className="size-10 rounded-full" />
          <div className="grid gap-2">
            <Skeleton className="h-4 w-48" />
            <Skeleton className="h-4 w-32" />
          </div>
        </div>
        <Separator orientation="vertical" className="h-10" />
        <Separator className="w-48 self-center" />
      </Section>
    </div>
  );
}
