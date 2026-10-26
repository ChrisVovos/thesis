import type { Observable } from 'rxjs';
import type {
  EssayMarkingProposal,
  EssayMarkingRequest,
} from '../../shared/models/marking.models';

/** The AI marking contract, expressed purely in domain terms. */
export abstract class MarkingGateway {
  /**
   * Asks the AI marker to propose a mark for one essay response.
   *
   * One request per call; nothing is sent to the marker until the examiner asks. A failed marking —
   * declined, timed out or unusable — arrives as a normalized error, never as a number.
   *
   * @param request The placement and the candidate response.
   */
  abstract proposeEssayMark(request: EssayMarkingRequest): Observable<EssayMarkingProposal>;
}
