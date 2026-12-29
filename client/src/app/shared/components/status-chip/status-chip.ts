import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { MatChipsModule } from '@angular/material/chips';
import type { ExamStatus } from '../../models/exam.models';
import type { DifficultyLevel, ItemStatus, ItemType } from '../../models/item.models';
import type { MarkingFlag } from '../../models/marking.models';

/** Human readable labels for the enumerations the interface renders. */
const LABELS: Readonly<Record<string, string>> = {
  MultipleChoiceSingleResponse: 'Single response',
  MultipleChoiceMultipleResponse: 'Multiple response',
  EitherOr: 'Either/or',
  Essay: 'Essay',
  Draft: 'Draft',
  InReview: 'In review',
  Approved: 'Approved',
  Published: 'Published',
  Retired: 'Retired',
  Archived: 'Archived',
  VeryEasy: 'Very easy',
  Easy: 'Easy',
  Medium: 'Medium',
  Hard: 'Hard',
  VeryHard: 'Very hard',
  Blank: 'Blank',
  OffTopic: 'Off topic',
  TooShort: 'Too short',
  TooLong: 'Too long',
  InstructionInResponse: 'Instruction in response',
  PossibleFactualError: 'Possible factual error',
  Unreadable: 'Unreadable',
  LanguageMismatch: 'Language mismatch',
};

/**
 * The palette that makes a value recognisable at a glance.
 *
 * Lifecycle statuses run neutral to green as an item matures, and an archived exam turns amber so it
 * stands apart from a draft. Difficulties run light to dark blue as
 * they get harder, and answer shapes use a separate violet family so the two are never confused. The
 * marker's flags use the warning family: amber for length, orange for something the examiner should
 * check, red for a response that could not really be marked.
 */
const CHIP_CLASS: Readonly<Record<string, string>> = {
  Draft: 'chip-neutral',
  InReview: 'chip-warn',
  Approved: 'chip-info',
  Published: 'chip-success',
  Retired: 'chip-muted',
  Archived: 'chip-warn',

  VeryEasy: 'chip-level-1',
  Easy: 'chip-level-2',
  Medium: 'chip-level-3',
  Hard: 'chip-level-4',
  VeryHard: 'chip-level-5',

  MultipleChoiceSingleResponse: 'chip-accent',
  MultipleChoiceMultipleResponse: 'chip-accent',
  EitherOr: 'chip-accent',
  Essay: 'chip-accent',

  TooShort: 'chip-warn',
  TooLong: 'chip-warn',
  InstructionInResponse: 'chip-caution',
  PossibleFactualError: 'chip-caution',
  Blank: 'chip-danger',
  OffTopic: 'chip-danger',
  Unreadable: 'chip-danger',
  LanguageMismatch: 'chip-danger',
};

/** Renders a lifecycle status, an answer shape, a difficulty or a marking flag as a labelled chip. */
@Component({
  selector: 'app-status-chip',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [MatChipsModule],
  template: `
    <mat-chip [class]="chipClass()" [attr.aria-label]="label()">{{ label() }}</mat-chip>
  `,
  styles: `
    mat-chip {
      font-size: 0.75rem;
      font-weight: 500;
      min-height: 1.5rem;
    }
  `,
})
export class StatusChip {
  /** The value to render. */
  readonly value = input.required<
    ItemStatus | ItemType | DifficultyLevel | ExamStatus | MarkingFlag | string
  >();

  /** The human readable label of the value. */
  protected label(): string {
    const value = this.value();
    return LABELS[value] ?? value;
  }

  /** The style class that colours the chip. */
  protected chipClass(): string {
    return CHIP_CLASS[this.value()] ?? 'chip-neutral';
  }
}
