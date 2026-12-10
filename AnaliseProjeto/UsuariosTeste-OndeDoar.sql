USE IdentityUsers;

INSERT INTO AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
SELECT UUID(), 'Administrador', 'ADMINISTRADOR', UUID()
WHERE NOT EXISTS (SELECT 1 FROM AspNetRoles WHERE NormalizedName = 'ADMINISTRADOR');

INSERT INTO AspNetUserRoles (UserId, RoleId)
SELECT usuario.Id, papel.Id
FROM AspNetUsers usuario
JOIN AspNetRoles papel ON papel.NormalizedName = 'ADMINISTRADOR'
WHERE usuario.NormalizedEmail = 'ADMINISTRADOR.TESTE@ONDEDOAR.COM'
  AND NOT EXISTS (SELECT 1 FROM AspNetUserRoles atual WHERE atual.UserId = usuario.Id AND atual.RoleId = papel.Id);

USE ondedoar;

INSERT INTO doador (nome, email, telefone)
SELECT 'Doador Teste', 'doador.teste@ondedoar.com', '79988888888'
WHERE NOT EXISTS (SELECT 1 FROM doador WHERE email = 'doador.teste@ondedoar.com');

INSERT INTO instituicao (nomeFantasia, razaoSocial, cnpj, cep, cidade, estado, telefone, email, horaAbertura, horaFechamento)
SELECT 'Instituição Teste', 'Instituição Teste Ltda', '11222333000181', '49000000', 'Aracaju', 'SE', '79999999999', 'instituicao.teste@ondedoar.com', '08:00:00', '17:00:00'
WHERE NOT EXISTS (SELECT 1 FROM instituicao WHERE email = 'instituicao.teste@ondedoar.com');
