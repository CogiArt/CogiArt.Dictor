// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The input area of an order in the answer window /w (the input bar /bar has its own field on the shared bar of CogiArt.Common): one text
 * area, the send command (Ctrl+Enter), the switch "take the text exactly as written" with the choice of the format (shown when it is on
 * or no model is set up, because then the text is always taken as written), the microphone and the paperclip. The microphone is the
 * headless speech input of CogiArt.Common (SpeechInputController, provided here, so the bar and the answer window each have their own). It
 * works as in CogiArt.Auditus: on a computer a click on the microphone switches the talk mode of this device on or off (switching it on asks
 * for the microphone once; refused, the reason is shown and it stays off) and puts the focus back into the field; while it is on, holding
 * the space bar in the text area talks and letting it go ends the recording (kcHoldToTalk: in an empty field at once, in a field with
 * text only after holding the key a moment, so a typed space stays a space at the caret; with the talk mode off the space bar only
 * types). A click during a recording ends it; on a phone or tablet a click records and a second click ends. When the local speech
 * service does not answer, the hint of the library offers to open the speech settings (the model choice); nothing switches to a cloud
 * model by itself. The recognised text is appended to the field, editable, and is never sent by itself: the owner sends it like a typed
 * text. Typing in the field clears the last speech hint. A text that came back without the AI correction it asked for is marked
 * "uncorrected" until it is sent (resetCorrection of the library) or the field is emptied. The microphone is offered while the
 * recognition is ready (asked when the field appears, when the window gets the focus and after a change of the speech settings). The
 * paperclip opens the file picker; files can also be dropped onto the area. Attachments go only with a model order (Dictor reads their
 * text and gives it to the model as data); they are checked here as the API checks them (PDF, DOCX, TXT, MD; 10 MB each; 5 at most) and
 * a refusal is shown inline with the file name. Turning on "take the text exactly as written" removes attached files and says why. The
 * attached files are listed as chips (name, size, remove). It only emits the order; posting it is the job of the page.
 * @param text - Two-way: the typed text (the page clears it after the order went through)
 * @param files - Two-way: the attached files (the page clears them after the order went through)
 * @param templates - The document templates; those that allow verbatim text form the format choice
 * @param modelConfigured - Whether a model is set up; without one every order is taken as written and takes no attachments
 * @param busy - Disables the area while an order is on its way
 * @param revising - The text is the next message of an open order, so the switch and the format choice are hidden
 * @param revisingVerbatim - The open order is verbatim: the text replaces the whole body (says so in the placeholder), no attachments
 * @param submitted - The order to post: text, verbatim, the chosen template (null when the model chooses) and the files
 */
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  input,
  model,
  output,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { BackgroundRequestsService } from '../../../application/shared/background-requests.service';
import { kcCutText } from '@cogiart/common/bar';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import {
  KcHoldToTalkDirective,
  KcSpeechLocalUnreachableHintComponent,
  RecognisedSpeech,
  SpeechInputController,
  SpeechSettingsRevisionService,
} from '@cogiart/common/speech';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faPaperclip, faPaperPlane } from '@fortawesome/free-solid-svg-icons';
import { TranslateModule } from '@ngx-translate/core';
import { ATTACHMENT_ACCEPT } from '../../../domain/constants/attachment-limits.constants';
import { OWNER_TEXT_MAX_LENGTH } from '../../../domain/constants/order-limits.constants';
import { addAttachments } from '../../../domain/helpers/attachment-check.helper';
import { fileSizeLabel } from '../../../domain/helpers/file-size.helper';
import { DocumentTemplate } from '../../../domain/models/orders/document-template.interface';
import { OrderInput } from '../../../domain/models/orders/order-input.interface';
import { COMMAND_ICONS } from '../icon-command/command-icons.constants';
import { IconCommandDirective } from '../icon-command/icon-command.directive';
import {
  MIC_PHASE_ICONS,
  MIC_PHASE_LABEL_KEYS,
  MIC_UNAVAILABLE_LABEL_KEY,
  MicTalkModeLabelKeys,
  TALK_PLACEHOLDER_KEY,
} from './order-input-mic.constants';
import { KcRefuseHeldKeyDirective } from '@cogiart/common/core';

const FILES_TYPE = 'Files';
const NAME_SEPARATOR = '\n';
const WORD_SEPARATOR = ' ';

@Component({
  selector: 'app-order-input',
  imports: [KcRefuseHeldKeyDirective, TranslateModule, FormsModule, FaIconComponent, IconCommandDirective, KcHoldToTalkDirective, KcSpeechLocalUnreachableHintComponent],
  providers: [SpeechInputController],
  templateUrl: './order-input.component.html',
  styleUrl: './order-input.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[class.order-input-dragging]': 'dragging()',
    '(dragover)': 'onDragOver($event)',
    '(dragleave)': 'onDragLeave()',
    '(drop)': 'onDrop($event)',
    '(window:focus)': 'onWindowFocus()',
  },
})
export class OrderInputComponent {
  readonly text = model('');
  readonly files = model<readonly File[]>([]);
  readonly templates = input<readonly DocumentTemplate[]>([]);
  readonly modelConfigured = input(false);
  readonly busy = input(false);
  readonly revising = input(false);
  readonly revisingVerbatim = input(false);
  readonly placeholderKey = computed(() =>
    this.revisingVerbatim()
      ? 'window.placeholder-revise-verbatim'
      : this.revising()
        ? 'window.placeholder-revise'
        : this.talkModeShown()
          ? TALK_PLACEHOLDER_KEY
          : 'window.placeholder',
  );
  readonly submitted = output<OrderInput>();

  readonly speech = inject(SpeechInputController);

  readonly sendIcon = faPaperPlane;
  readonly attachIcon = faPaperclip;
  readonly detachIcon = COMMAND_ICONS.detach;
  readonly textMaxLength = OWNER_TEXT_MAX_LENGTH;
  readonly accept = ATTACHMENT_ACCEPT;
  readonly sizeLabel = fileSizeLabel;
  readonly verbatimChosen = signal(false);
  readonly templateKey = signal('');
  readonly attachError = signal<{ readonly key: string; readonly name: string } | null>(null);
  readonly dragging = signal(false);

  readonly verbatimTemplates = computed(() => this.templates().filter((template) => template.verbatimAllowed));
  readonly verbatim = computed(() => this.verbatimChosen() || !this.modelConfigured());
  readonly showFormat = computed(() => !this.revising() && this.verbatim());
  readonly canSend = computed(() => !this.busy() && this.text().trim() !== '');
  readonly takesAttachments = computed(() => (this.revising() ? !this.revisingVerbatim() : !this.verbatim()));
  readonly canAttach = computed(() => !this.busy() && this.takesAttachments());
  readonly attachLabelKey = computed(() => (this.takesAttachments() ? 'window.attach' : 'window.attach-needs-model'));
  readonly fileNames = computed(() => this.files().map((file) => file.name).join(NAME_SEPARATOR));
  readonly recording = computed(() => this.speech.phase() === 'recording');
  readonly canRecord = computed(
    () => this.speech.available() && (this.recording() || this.speech.phase() === 'idle') && (!this.busy() || this.recording()),
  );
  readonly talkModeShown = computed(() => this.speech.available() && this.speech.talkMode());
  readonly micIcon = computed(() => MIC_PHASE_ICONS[this.speech.phase()]);
  readonly micWorking = computed(() => this.speech.phase() === 'starting' || this.speech.phase() === 'sending');
  readonly micTone = computed(() =>
    this.recording() ? 'attention' : this.speech.listening() || this.speech.talkMode() ? 'active' : 'default',
  );
  readonly micLabelKey = computed(() => {
    const phase = this.speech.phase();
    if (!this.speech.available()) return MIC_UNAVAILABLE_LABEL_KEY;
    if (phase !== 'idle') return MIC_PHASE_LABEL_KEYS[phase];
    if (this.speech.listening()) return MicTalkModeLabelKeys.LISTENING;
    if (!this.speech.talkModeOffered) return MIC_PHASE_LABEL_KEYS.idle;
    return this.speech.talkMode() ? MicTalkModeLabelKeys.SWITCH_OFF : MicTalkModeLabelKeys.SWITCH_ON;
  });
  readonly uncorrected = computed(() => this.speech.uncorrected() && this.text().trim() !== '');
  readonly holdToTalk = computed(() => this.talkModeShown() && this.speech.phase() === 'idle' && !this.busy());

  private readonly field = viewChild<ElementRef<HTMLTextAreaElement | HTMLInputElement>>('field');
  private readonly picker = viewChild<ElementRef<HTMLInputElement>>('picker');

  private readonly settingsRevision = inject(SpeechSettingsRevisionService).revision;
  private readonly background = inject(BackgroundRequestsService);

  constructor() {
    effect(() => {
      this.settingsRevision();
      untracked(() => this.speech.refresh());
    });
    this.speech.transcripts.pipe(takeUntilDestroyed()).subscribe((speech) => this.takeTranscript(speech));
    effect(() => {
      const first = this.verbatimTemplates()[0];
      if (first && !this.verbatimTemplates().some((template) => template.key === this.templateKey())) this.templateKey.set(first.key);
    });
  }

  focus(): void {
    this.field()?.nativeElement.focus();
  }

  refreshSpeech(): void {
    this.speech.refresh();
  }

  pressMicrophone(): void {
    if (!this.canRecord()) return;
    this.speech.press();
    if (this.speech.talkModeOffered) this.focus();
  }

  changeText(text: string): void {
    this.text.set(text);
    this.speech.clearMessage();
  }

  restoreText(text: string): void {
    this.text.set(text);
  }

  onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Enter' && (event.ctrlKey || event.metaKey)) this.send(event);
  }

  send(event: Event): void {
    event.preventDefault();
    if (!this.canSend()) return;
    const verbatim = !this.revising() && this.verbatim();
    this.attachError.set(null);
    this.speech.resetCorrection();
    this.submitted.emit({
      text: this.text(),
      verbatim,
      templateKey: verbatim ? this.templateKey() : null,
      files: this.takesAttachments() ? this.files() : [],
    });
  }

  chooseVerbatim(chosen: boolean): void {
    this.verbatimChosen.set(chosen);
    if (chosen && this.files().length > 0) {
      this.files.set([]);
      this.attachError.set({ key: 'window.attach-needs-model', name: '' });
    }
  }

  openPicker(): void {
    if (this.canAttach()) this.picker()?.nativeElement.click();
  }

  onPicked(event: Event): void {
    const element = event.target as HTMLInputElement;
    this.add([...(element.files ?? [])]);
    element.value = '';
  }

  remove(file: File): void {
    this.files.update((files) => files.filter((current) => current !== file));
    this.attachError.set(null);
  }

  removeAll(): void {
    this.files.set([]);
    this.attachError.set(null);
    this.focus();
  }

  onDragOver(event: DragEvent): void {
    if (!this.carriesFiles(event)) return;
    event.preventDefault();
    if (event.dataTransfer) event.dataTransfer.dropEffect = this.canAttach() ? 'copy' : 'none';
    this.dragging.set(this.canAttach());
  }

  onDragLeave(): void {
    this.dragging.set(false);
  }

  onDrop(event: DragEvent): void {
    if (!this.carriesFiles(event)) return;
    event.preventDefault();
    this.dragging.set(false);
    if (this.canAttach()) this.add([...(event.dataTransfer?.files ?? [])]);
    else this.attachError.set({ key: 'window.attach-needs-model', name: '' });
  }

  private takeTranscript(speech: RecognisedSpeech): void {
    const current = this.text().trimEnd();
    const joined = current === '' ? speech.text : `${current}${WORD_SEPARATOR}${speech.text}`;
    this.text.set(kcCutText(joined, this.textMaxLength));
    this.focus();
  }

  private add(added: readonly File[]): void {
    if (added.length === 0) return;
    const check = addAttachments(this.files(), added);
    this.files.set(check.accepted);
    this.attachError.set(check.errorKey === null ? null : { key: check.errorKey, name: check.fileName });
    this.focus();
  }

  private carriesFiles(event: DragEvent): boolean {
    return event.dataTransfer?.types.includes(FILES_TYPE) ?? false;
  }

  onWindowFocus(): void {
    this.background.run(() => this.refreshSpeech());
  }
}
