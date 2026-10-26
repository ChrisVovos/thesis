import { inject, Injectable } from '@angular/core';
import { Apollo } from 'apollo-angular';
import type { Observable } from 'rxjs';
import type {
  CriterionAttainment,
  EssayCriterionMark,
  EssayMarkingProposal,
  EssayMarkingRequest,
  MarkingConfidence,
  MarkingFlag,
} from '../../shared/models/marking.models';
import { MarkingGateway } from '../gateways/marking.gateway';
import { fromGraphQlEnum } from './enum-mapping';
import { runMutation } from './graphql-execution';
import { MARK_ESSAY_RESPONSE } from './marking.documents';

interface RawCriterionMark extends Omit<EssayCriterionMark, 'met'> {
  readonly met: string;
}

interface RawProposal extends Omit<EssayMarkingProposal, 'criteria' | 'confidence' | 'flags'> {
  readonly criteria: readonly RawCriterionMark[];
  readonly confidence: string;
  readonly flags: readonly string[];
}

/** The GraphQL implementation of {@link MarkingGateway}. */
@Injectable({ providedIn: 'root' })
export class GraphQlMarkingGateway extends MarkingGateway {
  private readonly apollo = inject(Apollo);

  /** @inheritdoc */
  override proposeEssayMark(request: EssayMarkingRequest): Observable<EssayMarkingProposal> {
    return runMutation<{ markEssayResponse: RawProposal }, EssayMarkingProposal>(
      this.apollo,
      MARK_ESSAY_RESPONSE,
      (data) => GraphQlMarkingGateway.toProposal(data.markEssayResponse),
      { input: request },
    );
  }

  private static toProposal(raw: RawProposal): EssayMarkingProposal {
    return {
      ...raw,
      criteria: raw.criteria.map((criterion) => ({
        ...criterion,
        met: fromGraphQlEnum<CriterionAttainment>(criterion.met),
      })),
      confidence: fromGraphQlEnum<MarkingConfidence>(raw.confidence),
      flags: raw.flags.map((flag) => fromGraphQlEnum<MarkingFlag>(flag)),
    };
  }
}
