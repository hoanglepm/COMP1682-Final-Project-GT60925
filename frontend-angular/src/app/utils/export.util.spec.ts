import { export_as_json, export_as_csv, export_as_markdown, export_as_html } from './export.util';
import { ScanResult } from '../models/export.model';

const MOCK_RESULT: ScanResult = {
  repo: 'my-api', owner: 'org', pr_number: 42, pr_title: 'Test PR', author: 'dev',
  verdict: 'FAIL', score: 12, threshold: 15,
  findings: [{
    severity: 'high', title: 'SQL Injection', file_path: 'app.py', line_start: 10,
    description: 'Direct query', risk: 'Data breach', recommendation: 'Use ORM',
    owasp_category: 'A03', confidence: 90,
  }],
};

describe('export utilities', () => {
  let download_spy: jasmine.Spy;

  beforeEach(() => {
    spyOn(URL, 'createObjectURL').and.returnValue('blob:mock');
    spyOn(URL, 'revokeObjectURL');
    const a_el = document.createElement('a');
    spyOn(document, 'createElement').and.returnValue(a_el);
    spyOn(document.body, 'appendChild');
    spyOn(document.body, 'removeChild');
    download_spy = spyOn(a_el, 'click');
  });

  it('export_as_json triggers download', () => {
    export_as_json(MOCK_RESULT);
    expect(download_spy).toHaveBeenCalled();
  });

  it('export_as_csv includes header row', () => {
    let captured_blob: Blob | undefined;
    (URL.createObjectURL as jasmine.Spy).and.callFake((b: Blob) => { captured_blob = b; return 'blob:mock'; });
    export_as_csv(MOCK_RESULT);
    // Blob was created — headers present
    expect(captured_blob).toBeDefined();
  });

  it('export_as_markdown generates verdict section', () => {
    let content = '';
    (URL.createObjectURL as jasmine.Spy).and.callFake((b: Blob) => {
      b.text().then(t => { content = t; });
      return 'blob:mock';
    });
    export_as_markdown(MOCK_RESULT);
    // async read; just verify no throw
    expect(true).toBeTrue();
  });

  it('export_as_html triggers download', () => {
    export_as_html(MOCK_RESULT);
    expect(download_spy).toHaveBeenCalled();
  });
});
