// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Page service of the keys for external AI tools (MCP): list, create and revoke. create hands the answer, which carries the
 * one-time key, straight to the caller (the key dialog) and keeps nothing of it.
 */
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { CreateMcpKeyRequest } from '../../domain/models/mcp/create-mcp-key-request.interface';
import { McpKeyCreated } from '../../domain/models/mcp/mcp-key-created.interface';
import { McpKeySummary } from '../../domain/models/mcp/mcp-key-summary.interface';
import { DataMcpService } from '../../infrastructure/api/data-mcp.service';

@Injectable({ providedIn: 'root' })
export class McpKeysService {
  private readonly api = inject(DataMcpService);

  list(): Observable<McpKeySummary[]> {
    return this.api.list();
  }

  create(request: CreateMcpKeyRequest): Observable<McpKeyCreated> {
    return this.api.create(request);
  }

  revoke(id: string): Observable<void> {
    return this.api.revoke(id);
  }
}
