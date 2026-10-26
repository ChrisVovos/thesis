import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import type { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import type {
  EssayMarkingProposal,
  EssayMarkingRequest,
} from '../../shared/models/marking.models';
import { MarkingGateway } from '../gateways/marking.gateway';

/** The REST implementation of {@link MarkingGateway}. */
@Injectable({ providedIn: 'root' })
export class RestMarkingGateway extends MarkingGateway {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.restBaseUrl}/exams`;

  /** @inheritdoc */
  override proposeEssayMark(request: EssayMarkingRequest): Observable<EssayMarkingProposal> {
    return this.http.post<EssayMarkingProposal>(
      `${this.baseUrl}/${request.examId}/items/${request.examItemId}/marking`,
      request,
    );
  }
}
