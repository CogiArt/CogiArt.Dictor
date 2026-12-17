// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * HTTP calls of the keys for external AI tools (MCP): list, create and revoke. The request-guard header comes from the interceptor.
 * Nothing is repeated: a repeated create would issue a second key. The key itself is only in the answer of the create call.
 * @param request - Label and visibility of the new key
 * @param id - The id of the key to revoke
 */
import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiRoutes } from '../../domain/constants/api-routes.constants';
import { CreateMcpKeyRequest } from '../../domain/models/mcp/create-mcp-key-request.interface';
import { McpKeyCreated } from '../../domain/models/mcp/mcp-key-created.interface';
import { McpKeySummary } from '../../domain/models/mcp/mcp-key-summary.interface';

@Injectable({ providedIn: 'root' })
export class DataMcpService {
  private readonly http = inject(HttpClient);

  list(): Observable<McpKeySummary[]> {
    return this.http.get<McpKeySummary[]>(ApiRoutes.MCP_KEYS);
  }

  create(request: CreateMcpKeyRequest): Observable<McpKeyCreated> {
    return this.http.post<McpKeyCreated>(ApiRoutes.MCP_KEYS, { label: request.label, visibility: request.visibility });
  }

  revoke(id: string): Observable<void> {
    return this.http.delete<void>(`${ApiRoutes.MCP_KEYS}/${encodeURIComponent(id)}`);
  }
}
