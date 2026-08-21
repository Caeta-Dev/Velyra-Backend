import os
import uuid
import sys
import datetime

# Tenta importar as dependências necessárias
try:
    import pandas as pd
    import pyodbc
except ImportError as e:
    print(f"Erro: Dependência ausente - {e.name}")
    print("Por favor, instale as dependências executando: pip install pandas pyodbc")
    sys.exit(1)

# Parâmetros de conexão
SERVER = '127.0.0.1,1433'
DATABASE = 'erp_alunos_db'
USERNAME = 'sa'
PASSWORD = 'VelyraERP#2026!'

# Tenta encontrar o driver correto instalado no Windows
available_drivers = [d for d in pyodbc.drivers() if 'SQL Server' in d]
if not available_drivers:
    print("Erro: Nenhum driver ODBC do SQL Server encontrado.")
    print("Instale o 'ODBC Driver for SQL Server' da Microsoft.")
    sys.exit(1)

# Escolhe o driver mais recente da lista
driver = available_drivers[-1]
print(f"Usando o driver: {driver}")

conn_str = (
    f"DRIVER={{{driver}}};"
    f"SERVER={SERVER};"
    f"DATABASE={DATABASE};"
    f"UID={USERNAME};"
    f"PWD={PASSWORD};"
    f"Encrypt=yes;"
    f"TrustServerCertificate=yes;"
)

try:
    conn = pyodbc.connect(conn_str)
    cursor = conn.cursor()
    print("Conexão ao banco de dados realizada com sucesso!")
except Exception as ex:
    print("Erro ao conectar no banco de dados:")
    print(ex)
    sys.exit(1)

def load_data(base_filename, expected_cols):
    xlsx_path = os.path.join(os.path.dirname(__file__), f"{base_filename}.xlsx")
    csv_path = os.path.join(os.path.dirname(__file__), f"{base_filename}.csv")
    
    if os.path.exists(xlsx_path):
        try:
            import openpyxl
        except ImportError:
            print(f"Erro: Para ler arquivos Excel (.xlsx), você precisa instalar o 'openpyxl'.")
            print("Por favor, execute: pip install openpyxl")
            sys.exit(1)
        print(f"Carregando dados de: {xlsx_path}")
        df = pd.read_excel(xlsx_path)
    elif os.path.exists(csv_path):
        print(f"Carregando dados de: {csv_path}")
        df = pd.read_csv(csv_path)
    else:
        print(f"Erro: Nem '{base_filename}.xlsx' nem '{base_filename}.csv' foram encontrados.")
        sys.exit(1)

    # Limpa espaços e mapeia colunas de forma case-insensitive
    col_map = {str(col).strip().lower(): col for col in df.columns}
    
    # Renomeia as colunas encontradas para a grafia esperada pelo script
    rename_dict = {}
    for expected in expected_cols:
        expected_lower = expected.lower()
        if expected_lower in col_map:
            rename_dict[col_map[expected_lower]] = expected
            
    df = df.rename(columns=rename_dict)
    
    # Valida se as colunas obrigatórias estão presentes
    missing_cols = [col for col in expected_cols if col not in df.columns]
    if missing_cols:
        print(f"\nErro no arquivo '{base_filename}': Colunas obrigatórias ausentes: {missing_cols}")
        print(f"Colunas encontradas no arquivo: {list(df.columns)}")
        sys.exit(1)
        
    return df

# 1. Importar Planos
print("\n--- Importando Planos ---")
df_planos = load_data('planos', ['Nome', 'Descricao', 'Valor', 'DuracaoMeses', 'Ativo'])

# Dicionário para armazenar mapeamento: Nome do Plano -> UUID do Plano
plano_mapping = {}

for index, row in df_planos.iterrows():
    # Verifica se já existe um plano com o mesmo nome para evitar duplicados
    cursor.execute("SELECT Id FROM Planos WHERE Nome = ?", (row['Nome'],))
    plano_db = cursor.fetchone()
    
    if plano_db:
        plano_id = plano_db[0]
        print(f"Plano '{row['Nome']}' já existe no banco com ID: {plano_id}")
    else:
        plano_id = str(uuid.uuid4())
        cursor.execute(
            """
            INSERT INTO Planos (Id, Nome, Descricao, Valor, DuracaoMeses, Ativo)
            VALUES (?, ?, ?, ?, ?, ?)
            """,
            (plano_id, row['Nome'], row['Descricao'], float(row['Valor']), int(row['DuracaoMeses']), bool(row['Ativo']))
        )
        print(f"Inserido Plano: '{row['Nome']}' com ID: {plano_id}")
        
    plano_mapping[row['Nome']] = plano_id

conn.commit()

# 2. Importar Alunos
print("\n--- Importando Alunos ---")
# Carrega dados sem exigir colunas rígidas na validação genérica
df_alunos = load_data('alunos', [])

# Identifica as colunas do df carregado
col_map = {str(col).strip().lower(): col for col in df_alunos.columns}

# Mapeia colunas encontradas para nomes padronizados
if 'nome do aluno' in col_map:
    df_alunos = df_alunos.rename(columns={col_map['nome do aluno']: 'Nome'})
elif 'nome' in col_map:
    df_alunos = df_alunos.rename(columns={col_map['nome']: 'Nome'})

if 'plano' in col_map:
    df_alunos = df_alunos.rename(columns={col_map['plano']: 'PlanoNome'})
elif 'planonome' in col_map:
    df_alunos = df_alunos.rename(columns={col_map['planonome']: 'PlanoNome'})

if 'situação' in col_map:
    df_alunos = df_alunos.rename(columns={col_map['situação']: 'Ativo'})
elif 'situacao' in col_map:
    df_alunos = df_alunos.rename(columns={col_map['situacao']: 'Ativo'})
elif 'ativo' in col_map:
    df_alunos = df_alunos.rename(columns={col_map['ativo']: 'Ativo'})

# Garante colunas mínimas
if 'Nome' not in df_alunos.columns or 'PlanoNome' not in df_alunos.columns:
    print(f"Erro: Colunas obrigatórias 'Nome/Nome do Aluno' e 'Plano/PlanoNome' não encontradas.")
    print(f"Colunas encontradas: {list(df_alunos.columns)}")
    sys.exit(1)

for index, row in df_alunos.iterrows():
    nome = str(row['Nome']).strip()
    
    # Email (Gera um se não existir na planilha)
    if 'Email' in df_alunos.columns and pd.notna(row['Email']):
        email = str(row['Email']).strip()
    else:
        email = f"{nome.lower().replace(' ', '')}@exemplo.com"
        
    # CPF (Gera um CPF fictício se não existir)
    if 'CPF' in df_alunos.columns and pd.notna(row['CPF']):
        cpf = str(row['CPF']).strip().replace('.', '').replace('-', '')
    else:
        cpf = f"{index:011d}"
        
    # DataNascimento (Gera uma data padrão se não existir)
    if 'DataNascimento' in df_alunos.columns and pd.notna(row['DataNascimento']):
        data_nascimento = row['DataNascimento']
    else:
        data_nascimento = '2000-01-01'
        
    # Ativo (Mapeia a coluna Situação/Ativo)
    if 'Ativo' in df_alunos.columns and pd.notna(row['Ativo']):
        sit = str(row['Ativo']).strip().lower()
        ativo = sit in ['ativo', 'ativa', 'sim', 'true', '1']
    else:
        ativo = True

    # Verifica se o aluno já existe (pelo CPF ou Email)
    cursor.execute("SELECT Id FROM Alunos WHERE CPF = ? OR Email = ?", (cpf, email))
    aluno_db = cursor.fetchone()
    
    if aluno_db:
        print(f"Aluno '{nome}' (CPF: {cpf}) já existe no banco.")
        continue
        
    # Vincula ao plano correto
    plano_nome = str(row['PlanoNome']).strip() if pd.notna(row['PlanoNome']) else '-'
    
    if plano_nome in ['', '-', 'nan']:
        plano_id = None
    else:
        # Busca no mapeamento de forma case-insensitive e sem espaços
        plano_key = plano_nome.lower()
        plano_id = None
        for k, v in plano_mapping.items():
            if k.strip().lower() == plano_key:
                plano_id = v
                break
                
        if not plano_id:
            # Tenta buscar direto no banco
            cursor.execute("SELECT Id FROM Planos WHERE LOWER(TRIM(Nome)) = LOWER(?)", (plano_nome,))
            plano_db = cursor.fetchone()
            if plano_db:
                plano_id = plano_db[0]
                plano_mapping[plano_nome] = plano_id
            else:
                # Cria o plano automaticamente
                plano_id = str(uuid.uuid4())
                
                # Tenta obter o valor da coluna 'Valor do Plano'
                valor_plano = 0.0
                col_valor = col_map.get('valor do plano')
                if col_valor and col_valor in row and pd.notna(row[col_valor]):
                    try:
                        val_str = str(row[col_valor]).replace('R$', '').replace(' ', '').replace('.', '').replace(',', '.')
                        valor_plano = float(val_str)
                    except ValueError:
                        pass
                
                cursor.execute(
                    """
                    INSERT INTO Planos (Id, Nome, Descricao, Valor, DuracaoMeses, Ativo)
                    VALUES (?, ?, ?, ?, ?, ?)
                    """,
                    (plano_id, plano_nome, f"Plano {plano_nome} importado da planilha", valor_plano, 1, True)
                )
                print(f"Criado Plano ausente automaticamente: '{plano_nome}' com Valor: {valor_plano}")
                plano_mapping[plano_nome] = plano_id
        
    aluno_id = str(uuid.uuid4())
    cursor.execute(
        """
        INSERT INTO Alunos (Id, Nome, Email, CPF, DataNascimento, Ativo, DataCadastro, PlanoId)
        VALUES (?, ?, ?, ?, ?, ?, ?, ?)
        """,
        (
            aluno_id,
            nome,
            email,
            cpf,
            data_nascimento,
            ativo,
            datetime.datetime.utcnow(),
            plano_id
        )
    )
    print(f"Inserido Aluno: '{nome}' associado ao plano '{plano_nome}'")

conn.commit()
cursor.close()
conn.close()

print("\nImportação de sementes concluída com sucesso!")
