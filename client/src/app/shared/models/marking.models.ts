/** How sure the marker is that its proposal would survive the examiner's review. */
export type MarkingConfidence = 'High' | 'Medium' | 'Low';

/** How far a response satisfies one criterion of the rubric. */
export type CriterionAttainment = 'Fully' | 'Partially' | 'NotMet';

/** A condition of the response the examiner should know about. */
export type MarkingFlag =
  | 'Blank'
  | 'OffTopic'
  | 'TooShort'
  | 'TooLong'
  | 'InstructionInResponse'
  | 'PossibleFactualError'
  | 'Unreadable'
  | 'LanguageMismatch';

/** One criterion the rubric guidance was decomposed into, and how the response fared on it. */
export interface EssayCriterionMark {
  readonly criterion: string;
  readonly pointsAvailable: number;
  readonly pointsAwarded: number;
  readonly met: CriterionAttainment;
  readonly evidence: string;
}

/**
 * The mark the AI marker proposes for one essay response.
 *
 * A proposal is advice to the examiner, never a mark: it pre-fills the "Award points" field and the
 * examiner remains free to change it. Nothing about it is persisted.
 */
export interface EssayMarkingProposal {
  readonly awardedScore: number;
  readonly maximumScore: number;
  readonly wordCount: number;
  readonly withinExpectedLength: boolean;
  readonly criteria: readonly EssayCriterionMark[];
  readonly feedbackForCandidate: string;
  readonly rationaleForExaminer: string;
  readonly confidence: MarkingConfidence;
  readonly needsHumanReview: boolean;
  readonly reviewReasons: readonly string[];
  readonly flags: readonly MarkingFlag[];
}

/** What the examiner asks the marker to mark: one response to one placement of one exam. */
export interface EssayMarkingRequest {
  readonly examId: string;
  readonly examItemId: string;
  readonly candidateResponse: string;
}
